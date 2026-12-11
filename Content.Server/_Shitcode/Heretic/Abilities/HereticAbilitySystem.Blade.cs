// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Reserve.Heretic.Components.PathSpecific.Blade;
using Content.Server.GameTicking.Rules;
using Content.Server._Reserve.Heretic.Components;
using Content.Server._Reserve.Heretic.Components.PathSpecific;
using Content.Server._Reserve.Heretic.Systems;
using Content.Server._Reserve.Heretic.Systems.PathSpecific;
using Content.Server.Heretic.Components;
using Content.Server.Heretic.Components.PathSpecific;
using Content.Server.Heretic.EntitySystems;
using Content.Server.Heretic.EntitySystems.PathSpecific;
using Content.Shared.Heretic;
using Content.Shared._Reserve.Heretic.Events;
using Robust.Shared.Utility;

namespace Content.Server.Heretic.Abilities;

public sealed partial class HereticAbilitySystem
{
/* Reserve: removed
    protected override void SubscribeBlade()
*/
    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnDomainExpansion(EventHereticDomainExpansion args)
    // Reserve end
    {
/* Reserve: removed
        base.SubscribeBlade();
*/
        DebugTools.Assert(args.MinRadius <= args.TileRadius); // Reserve: Trauma heretic

/* Reserve: removed
        SubscribeLocalEvent<EventHereticRealignment>(OnRealignment);
        SubscribeLocalEvent<HereticChampionStanceEvent>(OnChampionStance);
        SubscribeLocalEvent<EventHereticFuriousSteel>(OnFuriousSteel);
    }
*/
        var uid = args.Performer; // Reserve: Trauma heretic

/* Reserve: removed
    private void OnRealignment(EventHereticRealignment args)
    {
        if (!TryUseAbility(args))
*/
        if (!TryUseAbility(args, false) || !Heretic.TryGetHereticComponent(uid, out var heretic, out var mind)) // Reserve: Trauma heretic
            return;

/* Reserve: removed
        var ent = args.Performer;
*/
        var coords = Transform(uid).Coordinates; // Reserve: Trauma heretic

/* Reserve: removed
        RemCompDeferred<KnockedDownComponent>(ent);
        RemCompDeferred<StunnedComponent>(ent);
        RemCompDeferred<DelayedKnockdownComponent>(ent);
*/
        // Reserve start: Trauma heretic
        var query = EntityQueryEnumerator<BladeArenaComponent, TransformComponent>();
        while (query.MoveNext(out _, out _, out var xform))
        {
            if (!_transform.InRange(coords, xform.Coordinates, args.TileRadius * 2.5f))
                continue;
        // Reserve end

/* Reserve: removed
        _statusNew.TryRemoveStatusEffect(ent, SleepingSystem.StatusEffectForcedSleeping);
        _statusEffect.TryRemoveStatusEffect(ent, "Drowsiness");

        if (TryComp<StaminaComponent>(ent, out var stam))
        {
            if (stam.StaminaDamage >= stam.CritThreshold)
                _stam.ExitStamCrit(ent, stam);

            _stam.ToggleStaminaDrain(ent, args.StaminaRegenRate, true, true, args.StaminaRegenKey, ent);
            Dirty(ent, stam);
*/
            // Reserve start: Trauma heretic
            Popup.PopupEntity(Loc.GetString("heretic-ability-fail-arena-nearby"), uid, uid);
            return;
            // Reserve end
        }

/* Reserve: removed
        _standing.Stand(ent);
        _pulling.StopAllPulls(ent, stopPuller: false);
        if (_statusEffect.TryAddStatusEffect<PacifiedComponent>(ent, "Pacified", TimeSpan.FromSeconds(10f), true))
            _statusEffect.TryAddStatusEffect<RealignmentComponent>(ent, "Realignment", TimeSpan.FromSeconds(10f), true);
*/
        // Reserve start: Trauma heretic
        if (_arena.TrySpawnArena(coords, args.Arena, args.TileReplacement, args.MinRadius, args.TileRadius) is not
            { } arena)
        {
            Popup.PopupEntity(Loc.GetString("heretic-ability-fail-not-enough-space"), uid, uid);
            return;
        }
        // Reserve end

        heretic.Minions.Add(arena); // Reserve: Trauma heretic
        args.Handled = true;
    }

/* Reserve: removed
    private void OnChampionStance(HereticChampionStanceEvent args)
    {
        foreach (var part in _body.GetBodyChildren(args.Heretic))
        {
            if (!TryComp(part.Id, out WoundableComponent? woundable))
                continue;

            woundable.CanRemove = args.Negative;
            Dirty(part.Id, woundable);
        }
    }

*/
    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnFuriousSteel(EventHereticFuriousSteel args)
    {
        if (!TryUseAbility(args))
            return;

/* Reserve: removed
        var ent = args.Performer;

        _pblade.AddProtectiveBlade(ent);
        for (var i = 1; i < 3; i++)
        {
            Timer.Spawn(TimeSpan.FromSeconds(0.5f * i),
                () =>
                {
                    if (TerminatingOrDeleted(ent))
                        return;

                    _pblade.AddProtectiveBlade(ent);
                });
        }

        args.Handled = true;
*/
        StatusNew.TryUpdateStatusEffectDuration(args.Performer, args.StatusEffect, out _, args.StatusDuration); // Reserve: Trauma heretic
    }
}
