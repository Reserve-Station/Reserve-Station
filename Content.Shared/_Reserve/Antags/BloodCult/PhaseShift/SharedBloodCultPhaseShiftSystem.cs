// Based on wwdpublic (White Dream) Blood Cult
using System.Linq;
using Content.Shared.Interaction.Events;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Systems;
using Content.Shared.Movement.Systems;
using Content.Shared.StatusEffect;
using Content.Shared.Throwing;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Systems;

namespace Content.Shared._Reserve.Antags.BloodCult.PhaseShift;

/// <summary>
/// Isolated Blood Cult phase shift system for constructs such as Wraiths.
/// </summary>
public abstract class SharedBloodCultPhaseShiftSystem : EntitySystem
{
    [Dependency] private readonly INetManager _net = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly MovementSpeedModifierSystem _movement = default!;
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly PullingSystem _pulling = default!;
#pragma warning disable CS0618
    [Dependency] private readonly StatusEffectsSystem _statusEffects = default!;
#pragma warning restore CS0618

    public override void Initialize()
    {
        SubscribeLocalEvent<BloodCultPhaseShiftedComponent, ComponentStartup>(OnComponentStartup);

        SubscribeLocalEvent<BloodCultPhaseShiftedComponent, RefreshMovementSpeedModifiersEvent>(OnRefresh);
        SubscribeLocalEvent<BloodCultPhaseShiftedComponent, AttackAttemptEvent>(OnAttackAttempt);
        SubscribeLocalEvent<BloodCultPhaseShiftedComponent, ThrowAttemptEvent>(OnThrowAttempt);

        SubscribeLocalEvent<BloodCultPhaseShiftedComponent, ComponentShutdown>(OnComponentShutdown);
    }

    protected virtual void OnComponentStartup(Entity<BloodCultPhaseShiftedComponent> ent, ref ComponentStartup args)
    {
        if (_net.IsServer)
        {
            var pos = _transform.GetMapCoordinates(ent);
            Spawn(ent.Comp.PhaseInEffect, pos);
            _audio.PlayPvs(ent.Comp.PhaseInSound, Transform(ent).Coordinates);
        }

        if (TryComp<FixturesComponent>(ent, out var fixtures) && fixtures.FixtureCount >= 1)
        {
            var fixture = fixtures.Fixtures.First();
            ent.Comp.StoredMask = fixture.Value.CollisionMask;
            ent.Comp.StoredLayer = fixture.Value.CollisionLayer;
            Dirty(ent);
            _physics.SetCollisionMask(ent, fixture.Key, fixture.Value, ent.Comp.CollisionMask, fixtures);
            _physics.SetCollisionLayer(ent, fixture.Key, fixture.Value, ent.Comp.CollisionLayer, fixtures);
        }

        if (TryComp(ent, out PullableComponent? pullable))
            _pulling.TryStopPull(ent, pullable);

        _movement.RefreshMovementSpeedModifiers(ent);
    }

    private void OnRefresh(Entity<BloodCultPhaseShiftedComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        if (ent.Comp.LifeStage < ComponentLifeStage.Stopping)
            args.ModifySpeed(ent.Comp.MovementSpeedBuff, ent.Comp.MovementSpeedBuff);
    }

    private void OnAttackAttempt(Entity<BloodCultPhaseShiftedComponent> ent, ref AttackAttemptEvent args)
    {
        EndPhaseShift(ent);
    }

    private void OnThrowAttempt(Entity<BloodCultPhaseShiftedComponent> ent, ref ThrowAttemptEvent args)
    {
        EndPhaseShift(ent);
    }

    private void EndPhaseShift(Entity<BloodCultPhaseShiftedComponent> ent)
    {
#pragma warning disable CS0618
        if (_statusEffects.HasStatusEffect(ent, ent.Comp.StatusEffectId))
            _statusEffects.TryRemoveStatusEffect(ent, ent.Comp.StatusEffectId);
        else
            RemComp<BloodCultPhaseShiftedComponent>(ent);
#pragma warning restore CS0618
    }

    protected virtual void OnComponentShutdown(Entity<BloodCultPhaseShiftedComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        if (_net.IsServer)
        {
            Spawn(ent.Comp.PhaseOutEffect, _transform.GetMapCoordinates(ent));
            _audio.PlayPvs(ent.Comp.PhaseOutSound, ent);
        }

        if (TryComp<FixturesComponent>(ent, out var fixtures) && fixtures.FixtureCount >= 1)
        {
            var fixture = fixtures.Fixtures.First();

            _physics.SetCollisionMask(ent, fixture.Key, fixture.Value, ent.Comp.StoredMask, fixtures);
            _physics.SetCollisionLayer(ent, fixture.Key, fixture.Value, ent.Comp.StoredLayer, fixtures);
        }

        ent.Comp.MovementSpeedBuff = 1;
        _movement.RefreshMovementSpeedModifiers(ent);
    }
}
