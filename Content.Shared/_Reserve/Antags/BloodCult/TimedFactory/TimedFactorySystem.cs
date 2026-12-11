// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._White.RadialSelector;
using Content.Shared.ActionBlocker;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Popups;
using Content.Shared.UserInterface;
using Robust.Shared.Network;
using Robust.Shared.Timing;

namespace Content.Shared._Reserve.Antags.BloodCult.TimedFactory;

public sealed class TimedFactorySystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly INetManager _netManager = default!;

    [Dependency] private readonly ActionBlockerSystem _actionBlocker = default!;
    [Dependency] private readonly SharedAppearanceSystem _appearance = default!;
    [Dependency] private readonly SharedHandsSystem _hands = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly SharedUserInterfaceSystem _ui = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<TimedFactoryComponent, ActivatableUIOpenAttemptEvent>(OnTryOpenMenu);
        SubscribeLocalEvent<TimedFactoryComponent, RadialSelectorSelectedMessage>(OnPrototypeSelected);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var curTime = _timing.CurTime;
        var factoryQuery = EntityQueryEnumerator<TimedFactoryComponent>();
        while (factoryQuery.MoveNext(out var uid, out var factory))
        {
            if (factory.Active || curTime < factory.EndTime)
                continue;

            factory.Active = true;
            factory.EndTime = TimeSpan.Zero;
            Dirty(uid, factory);
            _appearance.SetData(uid, GenericCultVisuals.State, true);
        }
    }

    private void OnTryOpenMenu(Entity<TimedFactoryComponent> factory, ref ActivatableUIOpenAttemptEvent args)
    {
        if (HasComp<BloodCultDeconvertComponent>(args.User))
        {
            args.Cancel();
            return;
        }

        if (!factory.Comp.Active)
        {
            var remain = Math.Max(0, (int) Math.Ceiling((factory.Comp.EndTime - _timing.CurTime).TotalSeconds));
            _popup.PopupClient(Loc.GetString("timed-factory-cooldown", ("cooldown", remain)),
                factory,
                args.User);
            args.Cancel();
            return;
        }

        _ui.SetUiState(factory.Owner, RadialSelectorUiKey.Key, new TrackedRadialSelectorState(factory.Comp.Entries));
    }

    private void OnPrototypeSelected(Entity<TimedFactoryComponent> factory, ref RadialSelectorSelectedMessage args)
    {
        if (!factory.Comp.Active
            || string.IsNullOrEmpty(args.SelectedItem)
            || !HasComp<BloodCultistComponent>(args.Actor)
            || HasComp<BloodCultDeconvertComponent>(args.Actor)
            || !_actionBlocker.CanInteract(args.Actor, factory)
            || !ContainsEntry(factory.Comp.Entries, args.SelectedItem))
            return;

        factory.Comp.Active = false;
        factory.Comp.EndTime = _timing.CurTime + TimeSpan.FromSeconds(factory.Comp.Cooldown);
        Dirty(factory);
        _appearance.SetData(factory, GenericCultVisuals.State, false);
        _ui.CloseUi(factory.Owner, RadialSelectorUiKey.Key, args.Actor);

        if (!_netManager.IsServer)
            return;

        var product = SpawnAtPosition(args.SelectedItem, Transform(args.Actor).Coordinates);
        _hands.TryPickupAnyHand(args.Actor, product);
    }

    private static bool ContainsEntry(List<RadialSelectorEntry> entries, string selectedItem)
    {
        foreach (var entry in entries)
        {
            if (entry.Prototype == selectedItem)
                return true;

            if (entry.Category != null && ContainsEntry(entry.Category.Entries, selectedItem))
                return true;
        }

        return false;
    }
}
