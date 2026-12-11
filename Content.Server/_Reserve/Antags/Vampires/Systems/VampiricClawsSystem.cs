// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Reserve.Antags.Vampires;
using Content.Shared._Reserve.Antags.Vampires.Components;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Interaction.Events;
using Content.Shared.Popups;
using Content.Shared.Humanoid;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Mobs.Systems;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;

namespace Content.Server._Reserve.Antags.Vampires.Systems;

/// <summary>
/// Handles vampiric claws lifecycle and effects
/// </summary>
public sealed class VampiricClawsSystem : EntitySystem
{
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly SharedBloodstreamSystem _bloodstream = default!;
    [Dependency] private readonly HungerSystem _hunger = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly VampireSystem _vampire = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<VampiricClawsComponent, UseInHandEvent>(OnUseInHand);
        SubscribeLocalEvent<VampiricClawsComponent, MeleeHitEvent>(OnMeleeHit);
    }

    private void OnUseInHand(Entity<VampiricClawsComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;

        if (TryComp<VampireComponent>(args.User, out var vamp))
            ClearClawsReference(ent.Owner, vamp);

        _popup.PopupEntity(Loc.GetString("vampiric-claws-remove-popup"), ent.Owner, args.User);

        QueueDel(ent);
    }

    private void OnMeleeHit(Entity<VampiricClawsComponent> ent, ref MeleeHitEvent args)
    {
        if (!args.IsHit)
            return;

        if (!TryComp<VampireComponent>(args.User, out var vamp))
            return;

        var bloodGained = 0;
        var progressionGained = 0;
        foreach (var hitEntity in args.HitEntities)
        {
            if (hitEntity == args.User
                || !HasComp<HumanoidAppearanceComponent>(hitEntity)
                || HasComp<VampireComponent>(hitEntity)
                || HasComp<VampireThrallComponent>(hitEntity)
                || _mobState.IsDead(hitEntity)
                || !TryComp<BloodstreamComponent>(hitEntity, out var victimBlood))
                continue;

            var drunkFromTarget = vamp.BloodDrunkFromTargets.GetValueOrDefault(hitEntity, 0);
            var remaining = vamp.MaxBloodPerTarget - drunkFromTarget;
            if (remaining <= 0)
                continue;

            var gain = Math.Min(ent.Comp.BloodPerHit, remaining);
            if (!_bloodstream.TryModifyBloodLevel((hitEntity, victimBlood), -gain))
                continue;

            vamp.BloodDrunkFromTargets[hitEntity] = drunkFromTarget + gain;
            bloodGained += gain;

            // Mindless mobs only feed the vampire, they don't give progression
            if (_vampire.IsProgressionTarget(hitEntity))
                progressionGained += gain;
        }

        if (bloodGained > 0)
        {
            vamp.DrunkBlood += bloodGained;
            vamp.TotalBlood += progressionGained;

            vamp.BloodFullness = MathF.Min(vamp.MaxBloodFullness, vamp.BloodFullness + bloodGained);
            Dirty(args.User, vamp);

            RaiseLocalEvent(args.User, new VampireProgressionChangedEvent());

            if (TryComp<HungerComponent>(args.User, out var hunger))
                _hunger.ModifyHunger(args.User, bloodGained * 2, hunger);

            ent.Comp.HitsRemaining--;
            Dirty(ent);
            if (ent.Comp.HitsRemaining <= 0)
            {
                ClearClawsReference(ent.Owner, vamp);
                QueueDel(ent);
            }
        }
    }

    private void ClearClawsReference(EntityUid claws, VampireComponent vampire)
        => vampire.SpawnedClaws = vampire.SpawnedClaws == claws ? null : vampire.SpawnedClaws;
}
