using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using System.Linq;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Follower;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Input;
using Content.Shared.Projectiles;
using Content.Shared.StatusEffectNew;
using Content.Shared.StatusEffectNew.Components;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Weapons.Ranged.Events;
using Content.Shared.Weapons.Ranged.Systems;
using Content.Shared.Weapons.Reflect;
using Content.Goobstation.Common.Weapons;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Blade;
using Content.Shared._Reserve.Heretic.Components.StatusEffects;
using Content.Shared._Shitcode.Heretic.Systems.Abilities;
using Content.Shared._Goobstation.Heretic.Systems;
using Content.Shared._Shitcode.Heretic.Systems;
using Content.Shared._Reserve.Heretic.Systems;
using Content.Shared._Reserve.Heretic.Systems.Side;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Input.Binding;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Shared._Reserve.Heretic.Systems.PathSpecific.Blade;

[ByRefEvent]
public record struct ProtectiveBladeUsedEvent(Entity<ProtectiveBladeComponent> Used);

public sealed partial class ProtectiveBladeSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private IGameTiming _timing = default!;

    [Dependency] private FollowerSystem _follow = default!;
    [Dependency] private SharedGunSystem _gun = default!;
    [Dependency] private SharedTransformSystem _xform = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private ReflectSystem _reflect = default!;
    [Dependency] private StatusEffectsSystem _status = default!;
    [Dependency] private SharedHereticSystem _heretic = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedSacramentsSystem _sacraments = default!;

    public static readonly EntProtoId<ProtectiveBladeComponent> BladePrototype = "HereticProtectiveBlade";
    public static readonly EntProtoId BladeProjecilePrototype = "HereticProtectiveBladeProjectile";
    public static readonly SoundSpecifier BladeAppearSound = new SoundPathSpecifier("/Audio/Items/unsheath.ogg");
    public static readonly SoundSpecifier BladeBlockSound =
        new SoundPathSpecifier("/Audio/_Goobstation/Heretic/parry.ogg");

    public override void Initialize()
    {
        base.Initialize();

        CommandBinds.Builder
            .BindAfter(ContentKeyFunctions.ThrowItemInHand,
                new PointerInputCmdHandler(HandleThrowBlade),
                typeof(SharedHandsSystem))
            .Register<ProtectiveBladeSystem>();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_net.IsClient)
            return;

        var now = _timing.CurTime;

        var query = EntityQueryEnumerator<AddProtectiveBladesStatusEffectComponent, StatusEffectComponent>();
        while (query.MoveNext(out var uid, out var addBlades, out var status))
        {
            if (status.AppliedTo is not { } ent)
                continue;

            if (addBlades.ActiveBlades.Count >= addBlades.MaxBlades)
            {
                if (!addBlades.RefreshBlades)
                    QueueDel(uid);
                continue;
            }

            if (addBlades.NextUpdate > now)
                continue;

            addBlades.NextUpdate = now + addBlades.Interval;

            var blade = AddProtectiveBlade(ent, null);
            addBlades.ActiveBlades.Add(blade);
        }
    }

    [SubscribeLocalEvent]
    private void OnStatusBladeUsed(Entity<StatusEffectContainerComponent> ent, ref ProtectiveBladeUsedEvent args)
    {
        if (!_status.TryEffectsWithComp<AddProtectiveBladesStatusEffectComponent>(ent, out var effects))
            return;

        foreach (var effect in effects)
        {
            if (!effect.Comp1.RefreshBlades)
                continue;

            effect.Comp1.ActiveBlades.Remove(args.Used);
        }
    }

    [SubscribeLocalEvent]
    private void OnStopFollowing(Entity<ProtectiveBladeComponent> ent, ref StoppedFollowingEntityEvent args)
    {
        var ev = new ProtectiveBladeUsedEvent(ent);
        RaiseLocalEvent(ent.Comp.User, ref ev);
    }

    [SubscribeLocalEvent]
    private void OnBladeShutdown(Entity<ProtectiveBladeComponent> ent, ref ComponentShutdown args)
    {
        var ev = new ProtectiveBladeUsedEvent(ent);
        RaiseLocalEvent(ent.Comp.User, ref ev);
    }

    [SubscribeLocalEvent]
    private void OnBladeUsed(Entity<ProtectiveBladesComponent> ent, ref ProtectiveBladeUsedEvent args)
    {
        ent.Comp.Blades.Remove(args.Used);
        RefreshBlades(ent);
    }

    private bool RefreshBlades(Entity<ProtectiveBladesComponent> ent)
    {
        var count = ent.Comp.Blades.Count;
        ent.Comp.Blades = ent.Comp.Blades.Where(Exists).ToList();
        if (ent.Comp.Blades.Count > 0)
        {
            if (ent.Comp.Blades.Count != count)
                Dirty(ent);
            return true;
        }

        RemCompDeferred(ent, ent.Comp);
        return false;
    }

    private void ConsumeBlade(Entity<ProtectiveBladesComponent> ent, EntityUid blade)
    {
        ent.Comp.Blades.Remove(blade);
        PredictedQueueDel(blade);
        if (RefreshBlades(ent))
            Dirty(ent);
    }

    private bool HandleThrowBlade(ICommonSession? session, EntityCoordinates coords, EntityUid uid)
    {
        if (session?.AttachedEntity is not { Valid: true } player || !Exists(player) ||
            !coords.IsValid(EntityManager) || !_heretic.IsHereticOrGhoul(player) ||
            !TryComp(player, out ProtectiveBladesComponent? blades) ||
            _status.HasStatusEffect(player, blades.BlockShootStatus))
            return false;

        if (!_hands.ActiveHandIsEmpty(player))
            return false;

        ThrowProtectiveBlade((player, blades), uid, _xform.ToWorldPosition(coords));
        return false;
    }

    [SubscribeLocalEvent]
    private void OnProjectileReflectAttempt(Entity<ProtectiveBladesComponent> ent, ref ProjectileReflectAttemptEvent args)
    {
        if (args.Cancelled || !RefreshBlades(ent) || _sacraments.ShouldBlockDamage(ent.Owner, args.Component.Shooter))
            return;

        foreach (var blade in ent.Comp.Blades)
        {
            if (!TryComp<ReflectComponent>(blade, out var reflect))
                continue;

            if (!_reflect.TryReflectProjectile((blade, reflect), ent, args.ProjUid))
                continue;

            args.Cancelled = true;
            ConsumeBlade(ent, blade);
            break;
        }
    }

    [SubscribeLocalEvent]
    private void OnHitscanReflectAttempt(Entity<ProtectiveBladesComponent> ent, ref HitScanReflectAttemptEvent args)
    {
        if (args.Reflected || !RefreshBlades(ent) || _sacraments.ShouldBlockDamage(ent.Owner, args.Shooter))
            return;

        foreach (var blade in ent.Comp.Blades)
        {
            if (!TryComp<ReflectComponent>(blade, out var reflect))
                continue;

            if (!_reflect.TryReflectHitscan(
                    (blade, reflect),
                    ent,
                    args.Shooter,
                    args.SourceItem,
                    args.Direction,
                    args.Reflective,
                    args.Damage,
                    out var dir))
                continue;

            args.Direction = dir.Value;
            args.Reflected = true;
            ConsumeBlade(ent, blade);
            break;
        }
    }

    [SubscribeLocalEvent(after: [typeof(SharedHereticAbilitySystem), typeof(RiposteeSystem), typeof(SharedUnfathomableCurioSystem)])]
    private void OnBeforeHarmfulAction(Entity<ProtectiveBladesComponent> ent, ref BeforeHarmfulActionEvent args)
    {
        if (args.Cancelled || ent.Owner == args.User || args.Type != HarmfulActionType.Harm || !RefreshBlades(ent) || _sacraments.ShouldBlockDamage(ent.Owner, args.User))
            return;

        ConsumeBlade(ent, ent.Comp.Blades[0]);

        _audio.PlayPredicted(BladeBlockSound, ent, args.User);

        args.Cancel();
    }

    [SubscribeLocalEvent]
    private void OnTakeDamage(Entity<ProtectiveBladesComponent> ent, ref BeforeDamageChangedEvent args)
    {
        if (args.Cancelled || ent.Owner == args.Origin ||
            args.Damage.GetTotal() < 5 || !RefreshBlades(ent) || _sacraments.ShouldBlockDamage(ent.Owner, args.Origin))
            return;

        ConsumeBlade(ent, ent.Comp.Blades[0]);

        _audio.PlayPredicted(BladeBlockSound, ent, args.Origin);

        args.Cancelled = true;
    }

    public EntityUid AddProtectiveBlade(EntityUid ent, EntityUid? user, bool playSound = true)
    {
        var pblade = PredictedSpawnAtPosition(BladePrototype, Transform(ent).Coordinates);
        _follow.StartFollowingEntity(pblade, ent);
        if (playSound)
            _audio.PlayPredicted(BladeAppearSound, ent, user);

        var blade = Comp<ProtectiveBladeComponent>(pblade);
        var blades = EnsureComp<ProtectiveBladesComponent>(ent);
        blade.User = ent;
        blades.Blades.Add(pblade);
        Dirty(pblade, blade);
        Dirty(ent, blades);

        return pblade;
    }

    public bool ThrowProtectiveBlade(Entity<ProtectiveBladesComponent> origin, EntityUid targetEntity, Vector2 target)
    {
        if (!RefreshBlades(origin))
            return false;

        var blade = origin.Comp.Blades[0];

        var pos = _xform.GetWorldPosition(origin);
        var direction = target - pos;

        var proj = PredictedSpawnAtPosition(BladeProjecilePrototype, Transform(origin).Coordinates);
        _gun.ShootProjectile(proj, direction, Vector2.Zero, origin, origin, origin.Comp.ProjectileSpeed);
        if (targetEntity != EntityUid.Invalid)
            _gun.SetTarget(proj, targetEntity, out _);

        ConsumeBlade(origin, blade);

        _status.TryUpdateStatusEffectDuration(origin, origin.Comp.BlockShootStatus, out _, origin.Comp.BladeShootDelay);
        return true;
    }
}
