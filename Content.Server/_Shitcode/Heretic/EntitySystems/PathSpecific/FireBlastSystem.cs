// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Goobstation.Common.Religion;
using Content.Shared._Shitmed.Targeting;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Stunnable;
using Content.Shared.Atmos.Components;
using Content.Shared.Body;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Mobs.Components;
using Content.Shared.StatusEffectNew;
using Content.Server._Reserve.Physics;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.Ghoul;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Ash;
using Content.Shared._Shitcode.Heretic.Systems;
using Content.Shared._Reserve.Physics;
using Robust.Server.Audio;
using Robust.Server.GameObjects;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

using Robust.Shared.Prototypes;
using Content.Shared.Heretic;
using Content.Goobstation.Common.Physics;
using Content.Server.Body.Systems;
using Content.Server.Heretic.EntitySystems;

namespace Content.Server._Shitcode.Heretic.EntitySystems.PathSpecific;

/* Reserve: removed
public sealed class FireBlastSystem : SharedFireBlastSystem
*/
public sealed partial class FireBlastSystem : EntitySystem // Reserve: Trauma heretic
{
/* Reserve: removed
    [Dependency] private readonly PhysicsSystem _physics = default!;
    [Dependency] private readonly EntityLookupSystem _lookup = default!;
    [Dependency] private readonly FlammableSystem _flammable = default!;
    [Dependency] private readonly StunSystem _stun = default!;
    [Dependency] private readonly AudioSystem _audio = default!;
    [Dependency] private readonly SharedHereticSystem _heretic = default!;
*/
    // Reserve start: Trauma heretic
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedStaminaSystem _stam = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private FlammableSystem _flammable = default!;
    [Dependency] private StunSystem _stun = default!;
    [Dependency] private AudioSystem _audio = default!;
    [Dependency] private SharedHereticSystem _heretic = default!;
    [Dependency] private DamageableSystem _dmg = default!;
    [Dependency] private BodySystem _body = default!;
    [Dependency] private StatusEffectsSystem _status = default!;
    [Dependency] private TransformSystem _transform = default!;
    [Dependency] private ComplexJointVisualsSystem _joint = default!;
    [Dependency] private EntityQuery<FlammableComponent> _flammableQuery = default!;
    [Dependency] private EntityQuery<GhoulComponent> _ghoulQuery = default!;
    [Dependency] private EntityQuery<MobStateComponent> _mobQuery = default!;
    [Dependency] private EntityQuery<FireBlastedComponent> _fireBlastQuery = default!;
    // Reserve end

/* Reserve: removed
    public override void Initialize()
*/
    // Reserve start: Trauma heretic
    private HashSet<Entity<MobStateComponent>> _targets = new();

    private static readonly EntProtoId FireBlastStatusEffect = "StatusEffectFireBlasted";

    public override void Update(float frameTime)
    // Reserve end
    {
/* Reserve: removed
        base.Initialize();
*/
        base.Update(frameTime); // Reserve: Trauma heretic

/* Reserve: removed
        SubscribeLocalEvent<FireBlastedComponent, ComponentRemove>(OnRemove);
*/
        // Reserve start: Trauma heretic
        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<FireBlastedComponent, DamageableComponent>();
        while (query.MoveNext(out var uid, out var comp, out var dmg))
        {
            if (now < comp.NextUpdate)
                continue;

            comp.NextUpdate = now + comp.UpdateDelay;

            if (comp.Damage == 0f)
                continue;

            var damage = new DamageSpecifier
            {
                DamageDict =
                {
                    { "Heat", comp.Damage },
                },
            };

            _dmg.ChangeDamage((uid, dmg), damage, interruptsDoAfters: false, targetPart: TargetBodyPart.Vital);

            var stamDmg = comp.Damage * comp.StaminaDamageMultiplier;
            _stam.TakeOvertimeStaminaDamage(uid, stamDmg);
        }
        // Reserve end
    }

    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void UpdateBeams(Entity<FireBlastedComponent> ent, ref ComplexJointUpdateEvent args)
    {
        if (args.UpdatedIds.ContainsKey(ent.Comp.FireBlastBeamDataId))
            return;

        ent.Comp.ShouldBounce = false;
        _status.TryRemoveStatusEffect(ent, FireBlastStatusEffect);
    }

    [SubscribeLocalEvent]
    // Reserve end
    private void OnRemove(Entity<FireBlastedComponent> ent, ref ComponentRemove args)
    {
        if (TerminatingOrDeleted(ent))
            return;

/* Reserve: removed
        ClearBeamJoints((ent.Owner, ent.Comp));
*/
        _joint.ClearBeamJoints(ent.Owner, ent.Comp.FireBlastBeamDataId); // Reserve: Trauma heretic

        if (!ent.Comp.ShouldBounce || TrySendBeam(ent) || ent.Comp.HitEntities.Count < ent.Comp.BouncesForBonusEffect)
            return;

        BonusEffect(ent);
    }

    private void BonusEffect(Entity<FireBlastedComponent> origin)
    {
        var pos = Transform(origin).Coordinates;

        Spawn(origin.Comp.BonusEffect, pos);
        _audio.PlayPvs(origin.Comp.Sound, pos);

/* Reserve: removed
        var ghoulQuery = GetEntityQuery<GhoulComponent>();
        var flammableQuery = GetEntityQuery<FlammableComponent>();
        var mobStateQuery = GetEntityQuery<MobStateComponent>();
        var dmgQuery = GetEntityQuery<DamageableComponent>();
        var statusQuery = GetEntityQuery<StatusEffectsComponent>();
*/
        // Reserve start: Trauma heretic
        GetTargets(Transform(origin), origin.Comp.BonusRange);
        foreach (var ent in _targets)
        {
            var uid = ent.Owner;
        // Reserve end

/* Reserve: removed
        // Prioritize alive targets on fire, closest to origin
        var result = _lookup.GetEntitiesInRange(origin, origin.Comp.BonusRange, flags: LookupFlags.Dynamic)
            .Select(x => (x, flammableQuery.CompOrNull(x)))
            .Where(x => x.Item2 != null && x.Item1 != origin.Owner &&
                        (!_heretic.TryGetHereticComponent(x.Item1, out var heretic, out _) ||
                         heretic.CurrentPath != "Ash") &&
                        !ghoulQuery.HasComp(x.Item1) &&
                        mobStateQuery.HasComp(x.Item1));
*/
            // Reserve start: Trauma heretic
            _flammable.AdjustFireStacks(uid,
                origin.Comp.BonusFireStacks,
                null,
                true,
                origin.Comp.FireProtectionPenetration);
            // Reserve end

/* Reserve: removed
        foreach (var (uid, flam) in result)
        {
            _flammable.AdjustFireStacks(uid, origin.Comp.BonusFireStacks, flam, true, origin.Comp.FireProtectionPenetration);
*/
            // Reserve start: Trauma heretic
            _stun.KnockdownOrStun(uid, origin.Comp.BonusKnockdownTime);
            _dmg.ChangeDamage(uid, origin.Comp.FireBlastBonusDamage, targetPart: TargetBodyPart.Vital);
        }
    }
            // Reserve end

/* Reserve: removed
            if (statusQuery.TryComp(uid, out var status))
                _stun.KnockdownOrStun(uid, origin.Comp.BonusKnockdownTime, true);
*/
    // Reserve start: Trauma heretic
    private void GetTargets(TransformComponent xform, float range)
    {
        _targets.Clear();
        _lookup.GetEntitiesInRange(xform.Coordinates, range, _targets, flags: LookupFlags.Dynamic);
        _targets.RemoveWhere(x => ShouldSkipTarget(x.Owner));
    }
    // Reserve end

/* Reserve: removed
            if (!dmgQuery.TryComp(uid, out var dmg))
                continue;
*/
    // Reserve start: Trauma heretic
    private bool ShouldSkipTarget(EntityUid uid)
    {
        if (_ghoulQuery.HasComp(uid))
            return true; // leave ghouls alone
    // Reserve end

/* Reserve: removed
            Dmg.ChangeDamage((uid, dmg),
                origin.Comp.FireBlastBonusDamage * Body.GetVitalBodyPartRatio(uid),
                false,
                false,
                targetPart: TargetBodyPart.All,
                splitDamage: SplitDamageBehavior.SplitEnsureAll,
                canMiss: false);
        }
*/
        // Reserve start: Trauma heretic
        // ash heretics are immune
        return _heretic.TryGetHereticComponent(uid, out var heretic, out _) &&
               heretic.CurrentPath == HereticPath.Ash;
        // Reserve end
    }

    private bool TrySendBeam(Entity<FireBlastedComponent> origin)
    {
        // If the beam had already bounced at least once
        if (origin.Comp.HitEntities.Count > 0)
        {
            if (!TryComp(origin, out FlammableComponent? flammable))
                return false;

            if (!flammable.OnFire)
                return false;

            // Max bounces reached
            if (origin.Comp.HitEntities.Count >= origin.Comp.MaxBounces)
                return false;
        }

/* Reserve: removed
        var ghoulQuery = GetEntityQuery<GhoulComponent>();
        var flammableQuery = GetEntityQuery<FlammableComponent>();
        var mobStateQuery = GetEntityQuery<MobStateComponent>();
*/
        // Reserve start: Trauma heretic
        var xform = Transform(origin);
        var pos = _transform.GetWorldPosition(xform);
        // Reserve end

/* Reserve: removed
        var xform = Transform(origin);
        var pos = Xform.GetWorldPosition(xform);

*/
        GetTargets(xform, origin.Comp.FireBlastRange); // Reserve: Trauma heretic
        // Prioritize alive targets on fire, closest to origin
/* Reserve: removed
        var result = _lookup.GetEntitiesInRange(origin, origin.Comp.FireBlastRange, flags: LookupFlags.Dynamic)
            .Select(x => (x, flammableQuery.CompOrNull(x), mobStateQuery.CompOrNull(x),
                (Xform.GetWorldPosition(x) - pos).LengthSquared()))
            .Where(x => x is { Item2: not null, Item3: not null } && x.Item1 != origin.Owner &&
                        (!_heretic.TryGetHereticComponent(x.Item1, out var heretic, out _) || heretic.CurrentPath != "Ash") &&
                        !ghoulQuery.HasComp(x.Item1) &&
                        !Status.HasEffectComp<FireBlastedStatusEffectComponent>(x.Item1) &&
                        !origin.Comp.HitEntities.Contains(x.Item1))
            .OrderBy(x => x.Item3!.CurrentState)
*/
        // Reserve start: Trauma heretic
        var result = _targets
            .Select(x => (x, _flammableQuery.CompOrNull(x),
                (_transform.GetWorldPosition(x) - pos).LengthSquared()))
            .Where(x => x.Item2 != null && x.Item1.Owner != origin.Owner &&
                        !_fireBlastQuery.HasComp(x.Item1.Owner) &&
                        !origin.Comp.HitEntities.Contains(x.Item1.Owner))
            .OrderBy(x => x.Item1.Comp.CurrentState)
        // Reserve end
            .ThenByDescending(x => x.Item2!.OnFire)
/* Reserve: removed
            .ThenBy(x => x.Item4)
*/
            .ThenBy(x => x.Item3) // Reserve: Trauma heretic
            .FirstOrNull();

        if (result == null)
            return false;

/* Reserve: removed
        var (target, flam, _, _) = result.Value;
*/
        var (target, flam, _) = result.Value; // Reserve: Trauma heretic

        var ev = new BeforeCastTouchSpellEvent(target);
/* Reserve: removed
        RaiseLocalEvent(target, ev, true);
*/
        RaiseLocalEvent(target, ev, true); // Reserve: Trauma heretic

        var antimagic = ev.Cancelled;

        var time = origin.Comp.BeamTime;

        if (antimagic)
            time *= 2;

/* Reserve: removed
        if (!Status.TrySetStatusEffectDuration(target, FireBlastStatusEffect, time))
*/
        if (!_status.TrySetStatusEffectDuration(target, FireBlastStatusEffect, time)) // Reserve: Trauma heretic
            return false;

        var fireBlasted = EnsureComp<FireBlastedComponent>(target);
        fireBlasted.HitEntities = new(origin.Comp.HitEntities);
        fireBlasted.HitEntities.Add(origin);
        fireBlasted.Damage = antimagic ? 0f : 2f;
        fireBlasted.MaxBounces = origin.Comp.MaxBounces;
        fireBlasted.BeamTime = origin.Comp.BeamTime;
        Dirty(target, fireBlasted);

        // Send beam from target to origin so that we can easier remove it if we only have access to target
/* Reserve: removed
        var beam = EnsureComp<ComplexJointVisualsComponent>(target);
        beam.Data[GetNetEntity(origin)] =
            new ComplexJointVisualsData(origin.Comp.FireBlastBeamDataId, origin.Comp.FireBlastBeamSprite);
        Dirty(target, beam);
*/
        // Reserve start: Trauma heretic
        var data = new ComplexJointVisualsData(origin.Comp.FireBlastBeamDataId,
            origin.Comp.FireBlastBeamSprite,
            origin.Comp.FireBlastRange)
        {
            ReverseBeam = true,
        };
        _joint.CreateJoint(origin, target, data);
        // Reserve end

        _audio.PlayPvs(origin.Comp.Sound, xform.Coordinates);

        if (antimagic)
            return true;

        _flammable.AdjustFireStacks(target, origin.Comp.FireStacks, flam, true, origin.Comp.FireProtectionPenetration);

/* Reserve: removed
        Dmg.TryChangeDamage(target,
            origin.Comp.FireBlastDamage * Body.GetVitalBodyPartRatio(target),
            origin: origin,
            targetPart: TargetBodyPart.All,
            splitDamage: SplitDamageBehavior.SplitEnsureAll,
            canMiss: false);
*/
        _dmg.ChangeDamage(target.Owner, origin.Comp.FireBlastDamage, origin: origin, targetPart: TargetBodyPart.Vital); // Reserve: Trauma heretic

        return true;
    }

/* Reserve: removed
    protected override void BeamCollision(Entity<FireBlastedComponent> origin, EntityUid target)
*/
    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void BeamCollision(Entity<FireBlastedComponent> ent, ref ComplexJointCollisionEvent args)
    // Reserve end
    {
/* Reserve: removed
        base.BeamCollision(origin, target);

        var originPos = Xform.GetMapCoordinates(origin);
        var targetPos = Xform.GetMapCoordinates(target);

        var dir = (originPos.Position - targetPos.Position).Normalized();

        var ray = new CollisionRay(originPos.Position, dir, (int) CollisionGroup.Opaque);
        var result = _physics.IntersectRay(originPos.MapId, ray, origin.Comp.FireBlastRange, origin, false);

        var flammableQuery = GetEntityQuery<FlammableComponent>();
        var dmgQuery = GetEntityQuery<DamageableComponent>();
        var ghoulQuery = GetEntityQuery<GhoulComponent>();
        var mobStateQuery = GetEntityQuery<MobStateComponent>();

        foreach (var ent in result)
        {
            if (ent.HitEntity == target)
                continue;

            if (!mobStateQuery.HasComp(ent.HitEntity))
                return;

            if (ghoulQuery.HasComp(ent.HitEntity))
                continue;

            if (_heretic.TryGetHereticComponent(ent.HitEntity, out var heretic, out _) && heretic.CurrentPath == "Ash")
                continue;

            if (flammableQuery.TryComp(ent.HitEntity, out var flam))
                _flammable.AdjustFireStacks(ent.HitEntity, origin.Comp.CollisionFireStacks, flam, true, origin.Comp.FireProtectionPenetration);

            if (!dmgQuery.TryComp(ent.HitEntity, out var dmg))
                continue;

            Dmg.ChangeDamage((ent.HitEntity, dmg),
                origin.Comp.FireBlastBeamCollideDamage * Body.GetVitalBodyPartRatio(ent.HitEntity),
                false,
                false,
                targetPart: TargetBodyPart.All,
                splitDamage: SplitDamageBehavior.SplitEnsureAll,
                canMiss: false);
        }
    }

    private void ClearBeamJoints(Entity<FireBlastedComponent, ComplexJointVisualsComponent?> ent)
    {
        if (!Resolve(ent, ref ent.Comp2, false))
*/
        if (args.Data.Id != ent.Comp.FireBlastBeamDataId) // Reserve: Trauma heretic
            return;

/* Reserve: removed
        ent.Comp2.Data = ent.Comp2.Data.Where(x => x.Value.Id != ent.Comp1.FireBlastBeamDataId).ToDictionary();
*/
        var otherEntity = args.Hit.HitEntity; // Reserve: Trauma heretic

/* Reserve: removed
        if (ent.Comp2.Data.Count == 0)
            RemComp(ent.Owner, ent.Comp2);
        else
            Dirty(ent.Owner, ent.Comp2);
*/
        // Reserve start: Trauma heretic
        if (!_mobQuery.HasComp(otherEntity))
            return;

        if (ShouldSkipTarget(otherEntity))
            return;

        if (_flammableQuery.TryComp(otherEntity, out var flam))
        {
            _flammable.AdjustFireStacks(otherEntity,
                ent.Comp.CollisionFireStacks,
                flam,
                true,
                ent.Comp.FireProtectionPenetration);
        }

        _dmg.ChangeDamage(otherEntity, ent.Comp.FireBlastBeamCollideDamage, interruptsDoAfters: false, targetPart: TargetBodyPart.Vital);
        // Reserve end
    }
}
