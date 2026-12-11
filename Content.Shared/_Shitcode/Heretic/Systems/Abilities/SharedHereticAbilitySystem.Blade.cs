// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Common.Stunnable;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared.Damage.Events;
using Content.Shared.Damage.Systems;
using Content.Shared.Damage;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Slippery;
using Content.Shared.Standing;
using Content.Shared.StatusEffect;
using Content.Shared.Weapons.Melee.Events;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Blade;
using Content.Shared.Heretic;
using Content.Shared.Heretic.Prototypes;

namespace Content.Shared._Shitcode.Heretic.Systems.Abilities;

public abstract partial class SharedHereticAbilitySystem
{
    [Dependency] private SharedStaminaSystem _stam = default!; // Reserve: Trauma heretic

    private void SubscribeBlade() // Reserve: Trauma heretic
    {
        /* Reserve: removed
        // Protective blades prevent that
        // SubscribeLocalEvent<SilverMaelstromComponent, BeforeStaminaDamageEvent>(OnBeforeBladeStaminaDamage);
        // Still knocked down by a flashbang or something - it's fine
        // SubscribeLocalEvent<SilverMaelstromComponent, BeforeStatusEffectAddedEvent>(OnBeforeBladeStatusEffect);
        // Remove this after adding noslip heretic magboots side knowledge
        SubscribeLocalEvent<SilverMaelstromComponent, SlipAttemptEvent>(OnBladeSlipAttempt);
        SubscribeLocalEvent<SilverMaelstromComponent, GetClothingStunModifierEvent>(OnBladeStunModify);
        */
        SubscribeLocalEvent<SilverMaelstromComponent, DropHandItemsEvent>(OnBladeDropItems,
            before: [ typeof(SharedHandsSystem) ]); // Reserve: Trauma heretic
    }

    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnRiposte(HereticBladePassiveRiposteEvent args)
    {
        TryComp(args.Heretic, out RiposteeComponent? riposte);
        if (args.Negative)
        {
            if (riposte == null)
                return;

            riposte.Data.Remove(args.RiposteDataId);
            if (riposte.Data.Count == 0)
                RemCompDeferred(args.Heretic, riposte);

            return;
        }

        if (riposte?.Data.GetValueOrDefault(args.RiposteDataId) is { } data)
        {
            data.Cooldown = MathF.Min(data.Cooldown, args.Cooldown);
            return;
        }

        EnsureComp<RiposteeComponent>(args.Heretic).Data = new()
        {
            { args.RiposteDataId, new(args.Cooldown) }
        };
    }

    [SubscribeLocalEvent]
    private void OnMaelstromShutdown(Entity<SilverMaelstromComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        StatusNew.TryRemoveStatusEffect(ent, ent.Comp.Status);
    }

    [SubscribeLocalEvent]
    private void OnMaelstromStartup(Entity<SilverMaelstromComponent> ent, ref ComponentStartup args)
    {
        StatusNew.TryUpdateStatusEffectDuration(ent, ent.Comp.Status, out _);
    }

    [SubscribeLocalEvent]
    private void OnSacraments(EventHereticSacraments args)
    {
        if (!TryUseAbility(args))
            return;

        StatusNew.TryUpdateStatusEffectDuration(args.Performer, args.Status, args.Time);
    // Reserve end
    }

    private void OnBladeDropItems(Entity<SilverMaelstromComponent> ent, ref DropHandItemsEvent args)
    {
        args.Handled = true;
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnBladeStunModify(Entity<SilverMaelstromComponent> ent, ref GetClothingStunModifierEvent args)
    {
        args.Modifier *= 0.5f;
    }
    /* Reserve: removed

    private void OnBladeSlipAttempt(EntityUid uid, Component component, SlipAttemptEvent args)
    {
        args.NoSlip = true;
    }

    private void OnBeforeBladeStatusEffect(EntityUid uid, Component component, ref BeforeOldStatusEffectAddedEvent args)
    {
        if (args.EffectKey is not ("KnockedDown" or "Stun"))
            return;

        args.Cancelled = true;
    }

    private void OnBeforeBladeStaminaDamage(EntityUid uid, Component component, ref BeforeStaminaDamageEvent args)
    {
        if (args.Value <= 0
            || args.Source == uid)
            return;

        args.Cancelled = true;
    }
    */
}
