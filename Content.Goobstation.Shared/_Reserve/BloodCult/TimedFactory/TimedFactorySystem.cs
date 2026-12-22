// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.ActionBlocker;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.UserInterface;
using Content.Shared._White.RadialSelector;
using Robust.Shared.Timing;
using System.Linq;

namespace Content.Goobstation.Shared._Reserve.BloodCult.TimedFactory;

public sealed partial class TimedFactorySystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<TimedFactoryComponent>();
        while (query.MoveNext(out var uid, out var factory))
        {
            _appearance.SetData(uid, GenericCultVisuals.State, now >= factory.NextProduce);
        }
    }

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<TimedFactoryComponent> ent, ref MapInitEvent args)
    {
        ent.Comp.NextProduce = _timing.CurTime + ent.Comp.Cooldown;
        Dirty(ent);
    }

    [SubscribeLocalEvent]
    private void OnUIOpenAttempt(EntityUid uid, TimedFactoryComponent component, ActivatableUIOpenAttemptEvent args)
    {
        Entity<TimedFactoryComponent> ent = (uid, component);
        if (!CanUse(ent, args.User))
        {
            args.Cancel();
            return;
        }

        var now = _timing.CurTime;
        if (now >= ent.Comp.NextProduce)
            return;

        var cooldown = Math.Ceiling((ent.Comp.NextProduce - now).TotalSeconds);
        if (!args.Silent)
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("timed-factory-cooldown", ("cooldown", cooldown)), ent, args.User);
        args.Cancel();
    }

    [SubscribeLocalEvent]
    private void OnUIOpen(EntityUid uid, TimedFactoryComponent component, BeforeActivatableUIOpenEvent args)
    {
        _ui.SetUiState(uid, RadialSelectorUiKey.Key, new RadialSelectorState(component.Entries));
    }

    [SubscribeLocalEvent]
    private void OnPrototypeSelected(Entity<TimedFactoryComponent> ent, ref RadialSelectorSelectedMessage args)
    {
        var now = _timing.CurTime;
        if (now < ent.Comp.NextProduce || !CanUse(ent, args.Actor)
            || !_ui.IsUiOpen(ent.Owner, RadialSelectorUiKey.Key, args.Actor))
            return;

        var id = args.SelectedItem;
        if (!ent.Comp.Entries.Any(entry => entry.Prototype == id))
            return; // malf

        var user = args.Actor;
        // Reserve the cooldown before spawning or picking up the product.
        ent.Comp.NextProduce = now + ent.Comp.Cooldown;
        Dirty(ent);
        _appearance.SetData(ent, GenericCultVisuals.State, false);
        _ui.CloseUi(ent.Owner, RadialSelectorUiKey.Key);
        var product = PredictedSpawnAtPosition(id, Transform(user).Coordinates);
        _hands.TryPickupAnyHand(user, product);
    }

    private bool CanUse(EntityUid factory, EntityUid user)
        => !TerminatingOrDeleted(factory) && _cult.IsCultist(user)
            && _blocker.CanConsciouslyPerformAction(user)
            && _blocker.CanInteract(user, factory) && _blocker.CanComplexInteract(user)
            && _interaction.InRangeUnobstructed(user, factory);
}
