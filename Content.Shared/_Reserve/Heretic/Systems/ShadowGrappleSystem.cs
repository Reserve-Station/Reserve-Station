using System.Numerics;
using Content.Shared._Reserve.Heretic.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Inventory;
using Content.Shared.Light.Components;
using Content.Shared.Light.EntitySystems;
using Content.Shared.Mobs.Components;
using Content.Shared.Projectiles;
using Content.Shared.Stunnable;
using Content.Shared.Throwing;
using Robust.Shared.Containers;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Shared._Reserve.Heretic.Systems;

public sealed partial class ShadowGrappleSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly SharedJointSystem _joints = default!;
    [Dependency] private readonly ThrowingSystem _throwing = default!;
    [Dependency] private readonly DamageableSystem _damage = default!;
    [Dependency] private readonly SharedPoweredLightSystem _poweredLight = default!;
    [Dependency] private readonly SharedStunSystem _stun = default!;
    [Dependency] private readonly EntityLookupSystem _lookup = default!;
    [Dependency] private readonly SharedContainerSystem _container = default!;
    [Dependency] private readonly InventorySystem _inventory = default!;
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;
    [Dependency] private readonly EntityQuery<HandheldLightComponent> _handheldQuery = default!;
    [Dependency] private readonly EntityQuery<MobStateComponent> _mobQuery = default!;

    private const string GrappleJoint = "grappling";

    private static readonly EntProtoId Ash = "Ash";

    private readonly HashSet<Entity<PoweredLightComponent>> _lights = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ShadowGrappleProjectileComponent, ProjectileEmbedEvent>(OnEmbed);
        SubscribeLocalEvent<ShadowGrappleProjectileComponent, ProjectileHitEvent>(OnHit);
    }

    private void OnEmbed(Entity<ShadowGrappleProjectileComponent> ent, ref ProjectileEmbedEvent args)
    {
        if (!_timing.IsFirstTimePredicted || args.Shooter is not { } shooter)
            return;

        EnsureComp<JointComponent>(ent.Owner);
        var joint = _joints.CreateDistanceJoint(
            ent.Owner,
            shooter,
            anchorA: Vector2.Zero,
            anchorB: Vector2.Zero,
            id: $"{GrappleJoint}_{GetNetEntity(ent.Owner)}");

        joint.MinLength = ent.Comp.MinJointLength;
        joint.Stiffness = 10f;
        joint.Damping = 5f;
        Dirty(ent);
    }

    private void OnHit(Entity<ShadowGrappleProjectileComponent> ent, ref ProjectileHitEvent args)
    {
        if (args.Shooter is not { } shooter)
            return;

        var target = args.Target;

        if (_mobQuery.HasComp(target))
        {
            _damage.TryChangeDamage(target, ent.Comp.DamageOnHit);
            if (ent.Comp.BreakLights)
                BreakLightsOnTarget(target);

            _stun.TryAddParalyzeDuration(target, ent.Comp.StunTime);

            _physics.SetLinearVelocity(target, Vector2.Zero, wakeBody: false);
            _throwing.TryThrow(target, Transform(shooter).Coordinates, 10f, shooter, doSpin: true, compensateFriction: true);
            return;
        }

        if (ent.Comp.PullUser)
        {
            _physics.SetLinearVelocity(shooter, Vector2.Zero, wakeBody: false);
            _throwing.TryThrow(shooter, Transform(target).Coordinates, 10f, shooter, doSpin: true, compensateFriction: true);
        }

        if (ent.Comp.BreakLights)
            BreakNearbyLights(target, args.Shooter, ent.Comp.BreakLightsRange);
    }

    private void BreakNearbyLights(EntityUid target, EntityUid? user, float range = 1f)
    {
        _lights.Clear();
        _lookup.GetEntitiesInRange(Transform(target).Coordinates, range, _lights);
        foreach (var light in _lights)
        {
            if (!CanRemove(light))
                continue;

            _poweredLight.TryDestroyBulb(light.Owner, light.Comp, user);
        }
    }

    private void BreakLightsOnTarget(EntityUid target)
    {
        foreach (var slotEnt in _inventory.GetHandOrInventoryEntities(target))
        {
            if (!_handheldQuery.HasComp(slotEnt) || !CanRemove(slotEnt))
                continue;

            PredictedSpawnAtPosition(Ash, Transform(target).Coordinates);
            QueueDel(slotEnt);
        }
    }

    private bool CanRemove(EntityUid uid)
        => !_container.TryGetContainingContainer(uid, out var container) || _container.CanRemove(uid, container);
}
