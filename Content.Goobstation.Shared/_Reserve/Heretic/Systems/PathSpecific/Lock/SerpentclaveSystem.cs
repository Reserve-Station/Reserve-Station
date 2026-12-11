using Content.Shared._Reserve.Heretic.Events;
using Content.Shared._Reserve.Physics;
using Content.Shared._Shitcode.Heretic.Systems;
using Content.Shared._Reserve.Heretic.Systems;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using System.Linq;
using Content.Goobstation.Common.Singularity;
using Content.Shared.Damage.Systems;
using Content.Shared.Damage;
using Content.Shared.DoAfter;
using Content.Shared.Doors;
using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.Ghost;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Jittering;
using Content.Shared.Mobs.Systems;
using Content.Shared.Power.EntitySystems;
using Content.Shared.Silicons.StationAi;
using Content.Shared.Singularity.Components;
using Content.Shared.StatusEffect;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Ranged.Systems;

using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Lock;
using Content.Goobstation.Common.Physics;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Timing;

namespace Content.Goobstation.Shared._Reserve.Heretic.Systems.PathSpecific.Lock;

public sealed partial class SerpentclaveSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private LockPortalSystem _portal = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedHereticSystem _heretic = default!;
    [Dependency] private SharedStationAiSystem _ai = default!;
    [Dependency] private SharedDoorSystem _door = default!;
    [Dependency] private SharedGunSystem _gun = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedJitteringSystem _jitter = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedPowerReceiverSystem _power = default!;
    [Dependency] private SharedComplexJointVisualsSystem _joint = default!;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_net.IsClient)
            return;

        var now = _timing.CurTime;

        var query = EntityQueryEnumerator<LockTrappedDoorComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (now < comp.NextGrapple)
                continue;

            Grapple((uid, comp));
        }
    }

    [SubscribeLocalEvent]
    private void OnFieldThrow(ref ContainmentFieldThrowEvent args)
    {
        if (HasComp<LockTrappedDoorComponent>(args.Field) && _heretic.IsHereticOrGhoul(args.Entity))
            args.Cancelled = true;
    }

    [SubscribeLocalEvent]
    private void OnInteractAttempt(Entity<LockTrappedDoorComponent> ent, ref GettingInteractedWithAttemptEvent args)
    {
        if (_heretic.IsHereticOrGhoul(args.Uid))
            return;

        args.Cancelled = true;
        AggroTrappedDoor(ent, args.Uid);
    }

    [SubscribeLocalEvent]
    private void OnBeforeDoorOpen(Entity<LockTrappedDoorComponent> ent, ref BeforeDoorOpenedEvent args)
    {
        if (args.User is not { } user)
            return;

        if (!_mobState.IsAlive(user) && !HasComp<GhostComponent>(user))
        {
            args.Cancel();
            return;
        }

        if (_heretic.IsHereticOrGhoul(user) || HasComp<StunnedComponent>(user))
            return;

        AggroTrappedDoor(ent, user);
    }

    [SubscribeLocalEvent]
    private void OnDamageChanged(Entity<LockTrappedDoorComponent> ent, ref DamageChangedEvent args)
    {
        if (!args.DamageIncreased || args.DamageDelta is not { } delta || args.Origin is not { } origin)
            return;

        var total = delta.GetTotal();
        if (total <= 0)
            return;

        ent.Comp.SustainedDamage += total;
        Dirty(ent);

        if (ent.Comp.SustainedDamage > ent.Comp.DeathThreshold)
        {
            _audio.PlayPredicted(ent.Comp.DeathSound, ent, origin);
            _jitter.DoJitter(ent, ent.Comp.JitterTime, false);
            RemCompDeferred(ent, ent.Comp);
            return;
        }

        _audio.PlayPredicted(ent.Comp.DamageSound, ent, origin);
    }

    [SubscribeLocalEvent]
    private void OnShouldCrush(Entity<LockTrappedDoorComponent> ent, ref ShouldDoorCrushEvent args)
    {
        args.ShouldCrush = true;
        args.CrushDelay *= 0.75f;
    }

    [SubscribeLocalEvent]
    private void OnShutdown(Entity<LockTrappedDoorComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        RemCompDeferred<ContainmentFieldComponent>(ent);

        _power.SetNeedsPower(ent, true);

        if (TryComp(ent, out StationAiWhitelistComponent? whitelist))
            _ai.SetWhitelistEnabled((ent, whitelist), true);
    }

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<LockTrappedDoorComponent> ent, ref MapInitEvent args)
    {
        if (TryComp(ent, out StationAiWhitelistComponent? whitelist))
            _ai.SetWhitelistEnabled((ent, whitelist), false);

        _power.SetNeedsPower(ent, false);

        var field = EnsureComp<ContainmentFieldComponent>(ent);
        field.DestroyGarbage = false;
        field.ThrowForce = 10;

        var status = EnsureComp<StatusEffectsComponent>(ent);

        if (!status.AllowedEffects.Contains("Jitter"))
            status.AllowedEffects.Add("Jitter");

        _jitter.DoJitter(ent, ent.Comp.JitterTime, false, status: status);
    }

    [SubscribeLocalEvent]
    private void OnBeforeDoorClosed(Entity<LockTrappedDoorComponent> ent, ref BeforeDoorClosedEvent args)
    {
        if (ent.Comp.GrappleTarget != null || _door.GetColliding(ent).Any(_heretic.IsHereticOrGhoul))
        {
            args.Cancel();
            return;
        }

        args.PerformCollisionCheck = false;
    }

    [SubscribeLocalEvent]
    private void OnBeforeAutoClose(Entity<LockTrappedDoorComponent> ent, ref BeforeDoorAutoCloseEvent args)
    {
    }

    [SubscribeLocalEvent]
    private void OnDoAfter(Entity<SerpentclaveComponent> ent, ref SerpentclaveDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;

        if (args.Target is not { } target)
            return;

        if (_portal.IsDoorOccupied(target, args.User))
            return;

        var comp = EnsureComp<LockTrappedDoorComponent>(target);

        if (_heretic.IsHereticOrGhoul(args.User))
        {
            _audio.PlayPredicted(comp.AggroSound, target, args.User);
            return;
        }

        AggroTrappedDoor((target, comp), args.User);
    }

    [SubscribeLocalEvent]
    private void OnAfterInteract(Entity<SerpentclaveComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Target is not { } target || !HasComp<AirlockComponent>(args.Target))
            return;

        var doArgs = new DoAfterArgs(EntityManager,
            args.User,
            ent.Comp.DoAfterTime,
            new SerpentclaveDoAfterEvent(),
            ent,
            target,
            ent)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
            BreakOnWeightlessMove = false,
            MultiplyDelay = false,
        };

        if (_doAfter.TryStartDoAfter(doArgs))
            args.Handled = true;
    }

    private void Grapple(Entity<LockTrappedDoorComponent> ent)
    {
        if (ent.Comp.GrappleTarget is not { } target)
            return;

        ent.Comp.GrappleTarget = null;
        Dirty(ent);

        if (!Exists(target) || TerminatingOrDeleted(target))
            return;

        var xform = Transform(ent);
        var targetXform = Transform(target);
        if (xform.MapID != targetXform.MapID)
            return;

        var doorPos = _transform.GetWorldPosition(xform);
        var targetPos = _transform.GetWorldPosition(targetXform);
        if ((targetPos - doorPos).LengthSquared() <= 0.0001f)
            return;

        var proj = PredictedSpawnAtPosition(ent.Comp.ProjectileProto, xform.Coordinates);
        var projPos = _transform.GetWorldPosition(proj);
        var diff = targetPos - projPos;
        if (diff.LengthSquared() <= 0.0001f)
        {
            PredictedQueueDel(proj);
            return;
        }

        var dir = diff.Normalized();

        var data = new ComplexJointVisualsData("grapple", ent.Comp.JointSprite, null)
        {
            ShouldCollide = false,
            ReverseBeam = true,
        };
        _joint.CreateJoint(ent, proj, data);

        _gun.ShootProjectile(proj, dir, Vector2.Zero, ent, ent);
        _gun.SetTarget(proj, target, out _);
    }

    private void AggroTrappedDoor(Entity<LockTrappedDoorComponent> ent, EntityUid target)
    {
        if (!TryComp(ent, out DoorComponent? door) || !_mobState.IsAlive(target))
            return;

        if (TryComp(ent, out DoorBoltComponent? bolt))
            _door.SetBoltsDown((ent, bolt), false);

        _audio.PlayPredicted(ent.Comp.AggroSound, ent, target);

        if (door.State == DoorState.Open)
        {
            ent.Comp.GrappleTarget = target;
            Grapple(ent);
            return;
        }

        if (!_door.TryOpen(ent))
            return;

        if (ent.Comp.GrappleTarget != null)
            return;

        // Delay grapple for the door to have time to open first
        ent.Comp.GrappleTarget = target;
        ent.Comp.NextGrapple = _timing.CurTime + ent.Comp.GrappleDelay;
        Dirty(ent);
    }
}

[Serializable, NetSerializable]
public sealed partial class SerpentclaveDoAfterEvent : SimpleDoAfterEvent;
