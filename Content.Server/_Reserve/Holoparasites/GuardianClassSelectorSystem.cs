// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server.Guardian;
using Content.Shared._White.RadialSelector;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Robust.Server.GameObjects;

namespace Content.Server._Reserve.Holoparasites;

public sealed class GuardianClassSelectorSystem : EntitySystem
{
    [Dependency] private readonly UserInterfaceSystem _ui = default!;
    [Dependency] private readonly SharedHandsSystem _hands = default!;
    [Dependency] private readonly SharedInteractionSystem _interaction = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<GuardianClassSelectorComponent, RadialSelectorSelectedMessage>(OnChoice);
        SubscribeLocalEvent<GuardianClassSelectorComponent, BoundUIClosedEvent>(OnClosed);
    }

    public bool Contains(EntityUid injector, string prototype)
    {
        return TryComp<GuardianClassSelectorComponent>(injector, out var selector)
            && selector.Options.Any(option => option.Prototype == prototype);
    }

    public bool ShowIfConfigured(EntityUid injector, EntityUid user, EntityUid target)
    {
        if (!TryComp<GuardianClassSelectorComponent>(injector, out var selector))
            return false;

        if (!_hands.IsHolding(user, injector, out _))
            return true;

        selector.SelectingUser = user;
        selector.InjectionTarget = target;
        _ui.SetUiState(injector, RadialSelectorUiKey.Key, new RadialSelectorState(selector.Options, true));
        _ui.TryOpenUi(injector, RadialSelectorUiKey.Key, user);
        return true;
    }

    private void OnClosed(Entity<GuardianClassSelectorComponent> ent, ref BoundUIClosedEvent args)
    {
        if (!Equals(args.UiKey, RadialSelectorUiKey.Key) || ent.Comp.SelectingUser != args.Actor)
            return;

        ent.Comp.SelectingUser = null;
        ent.Comp.InjectionTarget = null;
    }

    private void OnChoice(Entity<GuardianClassSelectorComponent> ent, ref RadialSelectorSelectedMessage args)
    {
        var selector = ent.Comp;
        if (selector.SelectingUser != args.Actor || selector.InjectionTarget is not { } target)
            return;

        if (!Contains(ent.Owner, args.SelectedItem) ||
            !TryComp<GuardianCreatorComponent>(ent.Owner, out var injector) || injector.Used ||
            TerminatingOrDeleted(target) || !_hands.IsHolding(args.Actor, ent.Owner, out _) ||
            !_interaction.InRangeUnobstructed(args.Actor, target))
            return;

        // A selection is single-use, even if the injection is interrupted.
        selector.SelectingUser = null;
        selector.InjectionTarget = null;
        _ui.CloseUi(ent.Owner, RadialSelectorUiKey.Key, args.Actor);
        RaiseLocalEvent(ent.Owner, new GuardianClassChosenEvent(args.Actor, target, args.SelectedItem));
    }
}
