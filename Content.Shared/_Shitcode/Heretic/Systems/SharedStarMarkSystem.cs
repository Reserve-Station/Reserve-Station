using System.Linq;
using Content.Goobstation.Common.Religion;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared.StatusEffectNew;
using Robust.Shared.Physics.Events;
using Robust.Shared.Prototypes;
using Content.Shared.Coordinates.Helpers;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Damage;
using Content.Shared.Explosion.Components;
using Content.Shared.Heretic;
using Content.Shared.Mobs.Components;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Events;
using Content.Shared.Popups;
using Content.Shared.Trigger.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Network;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Spawners;
using Robust.Shared.Timing;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Tag;
using Content.Shared.Heretic.Components;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.Ghoul;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Cosmos;
using Content.Shared._Reserve.Heretic.Components.StatusEffects;

namespace Content.Shared._Shitcode.Heretic.Systems;

public abstract partial class SharedStarMarkSystem : EntitySystem // Reserve: Trauma heretic
{
    // Reserve start: Trauma heretic
    [Dependency] private INetManager _net = default!;
    [Dependency] private IGameTiming _timing = default!;

    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private StatusEffectsSystem _status = default!;
    [Dependency] private SharedStaminaSystem _stam = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedBroadphaseSystem _broadphase = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedHereticSystem _heretic = default!;
    [Dependency] private TagSystem _tag = default!;

    [Dependency] private EntityQuery<CosmicFieldComponent> _fieldQuery = default!;
    // Reserve end

    public static readonly EntProtoId StarMarkStatusEffect = "StatusEffectStarMark";
    public static readonly EntProtoId CosmicField = "WallFieldCosmic";

    private HashSet<Entity<CosmicFieldComponent>> _fields = new(); // Reserve: Trauma heretic

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CosmicFieldComponent, PreventCollideEvent>(OnPreventCollide);
        SubscribeLocalEvent<CosmicFieldComponent, StartCollideEvent>(OnStartCollide);

        SubscribeLocalEvent<StarMarkStatusEffectComponent, StatusEffectAppliedEvent>(OnApply);
        SubscribeLocalEvent<StarMarkStatusEffectComponent, StatusEffectRemovedEvent>(OnRemove);

        SubscribeLocalEvent<StarMarkComponent, PullStoppedMessage>(OnPullStop);
        SubscribeLocalEvent<StarMarkComponent, PullStartedMessage>(OnPullStart);
    }

    private void OnPullStart(Entity<StarMarkComponent> ent, ref PullStartedMessage args)
    {
        if (args.PulledUid == ent.Owner)
            RegenerateContacts(ent.Owner);
    }

    private void OnPullStop(Entity<StarMarkComponent> ent, ref PullStoppedMessage args)
    {
        if (args.PulledUid == ent.Owner)
            RegenerateContacts(ent.Owner);
    }

    private void OnRemove(Entity<StarMarkStatusEffectComponent> ent, ref StatusEffectRemovedEvent args)
    {
        if (_timing.ApplyingState)
            return;

        if (TerminatingOrDeleted(args.Target) || !TryComp(args.Target, out StarMarkComponent? mark))
            return;

        RemCompDeferred(args.Target, mark);
        RegenerateContacts(args.Target);
    }

    private void OnApply(Entity<StarMarkStatusEffectComponent> ent, ref StatusEffectAppliedEvent args)
    {
        if (_timing.ApplyingState)
            return;

        EnsureComp<StarMarkComponent>(args.Target);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // Reserve start: Trauma heretic
        var curTime = _timing.CurTime;

        var query2 =
            EntityQueryEnumerator<CosmosPassiveComponent, SpeedModifiedByContactComponent, StaminaComponent,
                PhysicsComponent>();
        while (query2.MoveNext(out var uid, out var passive, out _, out var stam, out var phys))
        {
            if (curTime < passive.NextUpdate)
                continue;

            passive.NextUpdate = curTime + passive.UpdateDelay;
            Dirty(uid, passive);

            if (stam.StaminaDamage <= 0f)
                continue;

            if (!_physics.GetContactingEntities(uid, phys).Any(_fieldQuery.HasComp))
                continue;

            _stam.TryTakeStamina(uid, passive.StaminaHeal, stam);
        }

        // Reserve end
        if (_net.IsClient)
            return;

        var query = EntityQueryEnumerator<CosmicTrailComponent, PhysicsComponent, TransformComponent>();
        while (query.MoveNext(out var trail, out var physics, out var xform))
        {
            if (trail.NextCosmicFieldTime > _timing.CurTime)
                continue;

            if (physics.LinearVelocity.LengthSquared() < 0.25)
                continue;

            trail.NextCosmicFieldTime = _timing.CurTime + trail.CosmicFieldPeriod;
            SpawnCosmicField(xform.Coordinates, trail.Strength, trail.CosmicFieldLifetime, predicted: false); // Reserve: Trauma heretic
        }
    }

    private void OnStartCollide(Entity<CosmicFieldComponent> ent, ref StartCollideEvent args)
    {
        if (args.OurFixture.Hard || ent.Comp.Strength < 2) // Reserve: Trauma heretic
            return;

        var other = args.OtherEntity;

        if (_tag.HasTag(other, ent.Comp.IgnoredTag) || !TryComp(other, out ActiveTimerTriggerComponent? trigger)) // Reserve: Trauma heretic
            return;

        // Defuse bombs
        RemComp(other, trigger);

        if (_net.IsClient)
            return;

        _audio.PlayPvs(ent.Comp.BombDefuseSound, other);
        _popup.PopupEntity(Loc.GetString(ent.Comp.BombDefusePopup, ("bomb", other)), other, PopupType.SmallCaution);
    }

    private void OnPreventCollide(Entity<CosmicFieldComponent> ent, ref PreventCollideEvent args)
    {
        if (args.OurFixture.Hard && (!HasComp<StarMarkComponent>(args.OtherEntity) ||
                                     TryComp(args.OtherEntity, out PullableComponent? pullable) &&
                                     pullable.Puller is { } puller &&
                                     (HasComp<StarGazerComponent>(puller) ||
                                      _heretic.TryGetHereticComponent(puller, out var heretic, out _) &&
                                      heretic.CurrentPath == HereticPath.Cosmos))) // Reserve: Trauma heretic
            args.Cancelled = true;
    }

    public void SpawnCosmicFieldLine(EntityCoordinates coords,
        DirectionFlag directions,
        int start,
        int end,
        int centerSkipRadius,
        int strength,
        // Reserve start: Trauma heretic
        float lifetime = 30f,
        bool predicted = true)
    {
        if (!predicted && _net.IsClient)
            return;

        // Reserve end
        if (start > end)
            return;

        var x = (directions & DirectionFlag.West) != 0 ? -1 : (directions & DirectionFlag.East) != 0 ? 1 : 0;
        var y = (directions & DirectionFlag.South) != 0 ? -1 : (directions & DirectionFlag.North) != 0 ? 1 : 0;

        for (var i = start; i <= end; i++)
        {
            if (centerSkipRadius > 0 && Math.Abs(i) < centerSkipRadius)
                continue;

            // Reserve start: Trauma heretic
            SpawnCosmicField(coords.Offset(new Vector2i(x * i, y * i)), strength, lifetime, predicted);
        }
    }

    public void SpawnCosmicFields(EntityCoordinates coords,
        int range,
        int strength,
        bool hollow = false,
        float lifetime = 30f,
        bool predicted = true)
    {
        if (!predicted && _net.IsClient)
            return;

            // Reserve end
        if (range < 0)
            return;

        for (var y = -range; y <= range; y++)
        {
            for (var x = -range; x <= range; x++)
            {
                // Reserve start: Trauma heretic
                if (hollow && Math.Abs(x) != range && Math.Abs(y) != range)
                    continue;

                SpawnCosmicField(coords.Offset(new Vector2i(x, y)), strength, lifetime, predicted);
                // Reserve end
            }
        }
    }

    // Reserve start: Trauma heretic
    public void SpawnCosmicField(EntityCoordinates coords, int strength, float lifetime = 30f, bool predicted = true)
    {
        if (!predicted && _net.IsClient)
    // Reserve end
            return;

        var spawnCoords = coords.SnapToGrid(EntityManager);

        // Reserve start: Trauma heretic
        _fields.Clear();
        _lookup.GetEntitiesInRange(spawnCoords, 0.1f, _fields, LookupFlags.Static);
        if (_fields.Count > 0)
        {
            foreach (var (lookEnt, comp) in _fields)
        // Reserve end
            {
                if (comp.Strength < strength)
                    InitializeCosmicField((lookEnt, comp), strength);

                if (TryComp(lookEnt, out TimedDespawnComponent? despawn) && despawn.Lifetime < lifetime)
                    despawn.Lifetime = lifetime;
            }

            return;
        }

        var ent = PredictedSpawnAtPosition(CosmicField, spawnCoords); // Reserve: Trauma heretic
        var xform = Transform(ent);
        _transform.AttachToGridOrMap(ent, xform);
        _transform.AnchorEntity((ent, xform));

        var field = EnsureComp<CosmicFieldComponent>(ent);
        InitializeCosmicField((ent, field), strength);

        EnsureComp<TimedDespawnComponent>(ent).Lifetime = lifetime;
    }

    public void ApplyStarMarkInRange(EntityCoordinates coords, EntityUid? user, float range)
    {
        var ents = _lookup.GetEntitiesInRange<MobStateComponent>(coords, range, LookupFlags.Dynamic);
        foreach (var entity in ents)
        {
            TryApplyStarMark(entity.AsNullable());
        }
    }

    public bool TryApplyStarMark(Entity<MobStateComponent?> entity, TimeSpan? delay = null) // Reserve: Trauma heretic
    {
        if (!Resolve(entity, ref entity.Comp, false) ||
            // Reserve start: Trauma heretic
            _heretic.TryGetHereticComponent(entity.Owner, out var heretic, out _) &&
            heretic.CurrentPath == HereticPath.Cosmos ||
            // Reserve end
            HasComp<GhoulComponent>(entity))
            return false;

        var ev = new BeforeCastTouchSpellEvent(entity, false);
        RaiseLocalEvent(entity, ev, true); // Reserve: Trauma heretic

        var result = !ev.Cancelled &&
                     // Reserve start: Trauma heretic
                     _status.TryUpdateStatusEffectDuration(entity,
                         StarMarkStatusEffect,
                         TimeSpan.FromSeconds(30),
                         delay);
                     // Reserve end

        if (!result)
            return false;

        RegenerateContacts(entity.Owner);
        return true;
    }

    protected virtual void InitializeCosmicField(Entity<CosmicFieldComponent> field, int strength)
    {
        field.Comp.Strength = strength;
        Dirty(field);

        if (strength < 3 || !TryComp(field, out VelocityModifierContactsComponent? modifier)) // Reserve: Trauma heretic
            return;

        modifier.IsActive = true;
        Dirty(field.Owner, modifier);
    }

    private void RegenerateContacts(Entity<PhysicsComponent?, FixturesComponent?, TransformComponent?> ent)
    {
        if (!Resolve(ent, ref ent.Comp1, ref ent.Comp2, ref ent.Comp3, false))
            return;

        _broadphase.RegenerateContacts(ent);
    }
}
