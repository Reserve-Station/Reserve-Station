// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Guardian;
using Content.Shared._Reserve.Holoparasites;
using Content.Shared.Actions;
using Content.Shared.Damage.Systems;
using Content.Shared.Mobs.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.Physics;
using Content.Shared.Stealth;
using Content.Shared.Stealth.Components;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Timing;

namespace Content.Server._Reserve.Holoparasites;

public sealed class GuardianPhaseSystem : EntitySystem
{
    [Dependency] private readonly GuardianSystem _guardians = default!;
    [Dependency] private readonly SharedActionsSystem _actions = default!;
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;
    [Dependency] private readonly SharedStealthSystem _stealth = default!;
    [Dependency] private readonly MovementSpeedModifierSystem _movement = default!;
    [Dependency] private readonly DamageableSystem _damage = default!;
    [Dependency] private readonly IGameTiming _clock = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<GuardianPhaseComponent, MapInitEvent>(OnInit);
        SubscribeLocalEvent<GuardianPhaseComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<GuardianPhaseComponent, ReserveGuardianPhaseEvent>(OnAction);
        SubscribeLocalEvent<GuardianPhaseComponent, GuardianReturnedToHostEvent>(OnReturn);
        SubscribeLocalEvent<GuardianPhaseComponent, RefreshMovementSpeedModifiersEvent>(OnSpeed);
        SubscribeLocalEvent<GuardianPhaseComponent, MeleeHitEvent>(OnAttack);
    }

    private void OnInit(Entity<GuardianPhaseComponent> ent, ref MapInitEvent args)
    {
        _actions.AddAction(ent.Owner, ref ent.Comp.AbilityEntity, ent.Comp.Ability);
    }

    private void OnShutdown(Entity<GuardianPhaseComponent> ent, ref ComponentShutdown args)
    {
        if (!TerminatingOrDeleted(ent.Owner))
        {
            if (TryComp<GuardianComponent>(ent.Owner, out var link))
                RecallAndFinish(ent, link);
            else
                Finish(ent);
        }

        _actions.RemoveAction(ent.Owner, ent.Comp.AbilityEntity);
    }

    private void OnAction(Entity<GuardianPhaseComponent> ent, ref ReserveGuardianPhaseEvent args)
    {
        if (args.Handled || !TryComp<GuardianComponent>(ent.Owner, out var guardian) || guardian.Host == null)
            return;

        if (ent.Comp.Deadline != null)
        {
            RecallAndFinish(ent, guardian);
            args.Handled = true;
            return;
        }

        // Incorporeality is prepared before leaving the host, never in the middle of combat.
        if (guardian.GuardianLoose || !TryComp<FixturesComponent>(ent.Owner, out var fixtures))
            return;

        var phase = ent.Comp;
        phase.NormalRange = guardian.DistanceAllowed;
        phase.Deadline = _clock.CurTime + phase.Duration;
        guardian.DistanceAllowed = phase.ExtendedRange;
        foreach (var (id, fixture) in fixtures.Fixtures)
        {
            phase.CollisionSnapshot.Add(id, (fixture.CollisionLayer, fixture.CollisionMask));
            _physics.SetCollisionLayer(ent.Owner, id, fixture, 0, fixtures);
            _physics.SetCollisionMask(ent.Owner, id, fixture, (int) CollisionGroup.GhostImpassable, fixtures);
        }

        phase.CreatedStealth = !TryComp<StealthComponent>(ent.Owner, out var cloak);
        cloak ??= EnsureComp<StealthComponent>(ent.Owner);
        phase.PreviousVisibility = _stealth.GetVisibility(ent.Owner, cloak);
        _stealth.SetVisibility(ent.Owner, -1f, cloak);
        _actions.SetToggled(phase.AbilityEntity, true);
        _movement.RefreshMovementSpeedModifiers(ent.Owner);
        args.Handled = true;
    }

    private void OnReturn(Entity<GuardianPhaseComponent> ent, ref GuardianReturnedToHostEvent args)
    {
        Finish(ent);
    }

    private void OnSpeed(Entity<GuardianPhaseComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        if (ent.Comp.Deadline.HasValue)
            args.ModifySpeed(ent.Comp.PhaseSpeed, ent.Comp.PhaseSpeed);
    }

    private void OnAttack(Entity<GuardianPhaseComponent> ent, ref MeleeHitEvent args)
    {
        if (ent.Comp.Deadline == null || !args.IsHit || args.User != ent.Owner ||
            !TryComp<GuardianComponent>(ent.Owner, out var guardian) || !guardian.GuardianLoose)
            return;

        foreach (var victim in args.HitEntities)
        {
            if (victim == guardian.Host || TerminatingOrDeleted(victim) || !HasComp<MobStateComponent>(victim))
                continue;

            // Only a successful strike against a mob spends the ambush bonus.
            _damage.ChangeDamage(victim, args.BaseDamage * ent.Comp.StrikeMultiplier,
                ignoreResistances: true, origin: ent.Owner);
            RecallAndFinish(ent, guardian);
            break;
        }
    }

    private void RecallAndFinish(Entity<GuardianPhaseComponent> ent, GuardianComponent guardian)
    {
        // Restoring solid collision inside a wall is unsafe, so cancel or expire at the host.
        if (guardian.GuardianLoose && guardian.Host is { } host &&
            TryComp<GuardianHostComponent>(host, out var hosting) && hosting.HostedGuardian == ent.Owner)
            _guardians.ToggleGuardian(host, hosting);

        Finish(ent);
    }

    private void Finish(Entity<GuardianPhaseComponent> ent)
    {
        var phase = ent.Comp;
        if (phase.Deadline == null)
            return;

        phase.Deadline = null;
        if (TryComp<GuardianComponent>(ent.Owner, out var link))
            link.DistanceAllowed = phase.NormalRange;

        if (TryComp<FixturesComponent>(ent.Owner, out var fixtures))
        {
            foreach (var (id, original) in phase.CollisionSnapshot)
            {
                if (!fixtures.Fixtures.TryGetValue(id, out var fixture))
                    continue;

                _physics.SetCollisionMask(ent.Owner, id, fixture, original.Mask, fixtures);
                _physics.SetCollisionLayer(ent.Owner, id, fixture, original.Layer, fixtures);
            }
        }

        phase.CollisionSnapshot.Clear();
        if (phase.CreatedStealth)
            RemComp<StealthComponent>(ent.Owner);
        else if (TryComp<StealthComponent>(ent.Owner, out var cloak))
            _stealth.SetVisibility(ent.Owner, phase.PreviousVisibility, cloak);

        _movement.RefreshMovementSpeedModifiers(ent.Owner);
        _actions.SetToggled(phase.AbilityEntity, false);
        _actions.SetCooldown(phase.AbilityEntity, phase.Cooldown);
    }

    public override void Update(float frameTime)
    {
        var phases = EntityQueryEnumerator<GuardianPhaseComponent, GuardianComponent>();
        while (phases.MoveNext(out var uid, out var phase, out var guardian))
        {
            if (phase.Deadline is { } deadline && _clock.CurTime >= deadline)
                RecallAndFinish((uid, phase), guardian);
        }
    }
}
