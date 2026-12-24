// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server.Guardian;
using Content.Shared._Reserve.Holoparasites;
using Content.Shared.Actions;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Audio.Systems;

namespace Content.Server._Reserve.Holoparasites;

public sealed class GuardianChargedStrikeSystem : EntitySystem
{
    [Dependency] private readonly SharedActionsSystem _actions = default!;
    [Dependency] private readonly SharedHandsSystem _hands = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<GuardianChargedStrikeComponent, MapInitEvent>(OnInit);
        SubscribeLocalEvent<GuardianChargedStrikeComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<GuardianChargedStrikeComponent, ReserveGuardianDisarmEvent>(OnCharge);
        SubscribeLocalEvent<GuardianChargedStrikeComponent, MeleeHitEvent>(OnHit);
    }

    private void OnInit(Entity<GuardianChargedStrikeComponent> ent, ref MapInitEvent args)
    {
        _actions.AddAction(ent.Owner, ref ent.Comp.AbilityEntity, ent.Comp.Ability);
    }

    private void OnShutdown(Entity<GuardianChargedStrikeComponent> ent, ref ComponentShutdown args)
    {
        _actions.RemoveAction(ent.Owner, ent.Comp.AbilityEntity);
    }

    private void OnCharge(Entity<GuardianChargedStrikeComponent> ent, ref ReserveGuardianDisarmEvent args)
    {
        if (args.Handled || ent.Comp.Charged || !TryComp<GuardianComponent>(ent.Owner, out var link) || link.Host == null)
            return;

        ent.Comp.Charged = true;
        _actions.SetToggled(ent.Comp.AbilityEntity, true);
        _audio.PlayPvs(ent.Comp.ChargeSound, ent.Owner);
        args.Handled = true;
    }

    private void OnHit(Entity<GuardianChargedStrikeComponent> ent, ref MeleeHitEvent args)
    {
        if (!ent.Comp.Charged || !args.IsHit || args.User != ent.Owner ||
            !TryComp<GuardianComponent>(ent.Owner, out var link) || !link.GuardianLoose)
            return;

        foreach (var victim in args.HitEntities)
        {
            if (victim == link.Host || TerminatingOrDeleted(victim) || !HasComp<HandsComponent>(victim))
                continue;

            ent.Comp.Charged = false;
            _actions.SetToggled(ent.Comp.AbilityEntity, false);
            foreach (var handId in _hands.EnumerateHands(victim).ToList())
                _hands.TryDrop(victim, handId, checkActionBlocker: false);

            break;
        }
    }
}
