// Based on wwdpublic (White Dream) Blood Cult
using Content.Server.Hands.Systems;
using Content.Server.Popups;
using Content.Shared._Reserve.Antags.BloodCult;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.Items.VoidTorch;
using Content.Shared._White.ListViewSelector;
using Content.Shared.ActionBlocker;
using Content.Shared.Interaction;
using Content.Shared.Item;
using Robust.Server.Audio;
using Robust.Server.GameObjects;
using Robust.Shared.Containers;

namespace Content.Server._Reserve.Antags.BloodCult.Items.VoidTorch;

public sealed class VoidTorchSystem : EntitySystem
{
    [Dependency] private readonly ActionBlockerSystem _actionBlocker = default!;
    [Dependency] private readonly AppearanceSystem _appearance = default!;
    [Dependency] private readonly AudioSystem _audio = default!;
    [Dependency] private readonly SharedContainerSystem _container = default!;
    [Dependency] private readonly HandsSystem _hands = default!;
    [Dependency] private readonly SharedInteractionSystem _interaction = default!;
    [Dependency] private readonly TransformSystem _transform = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<VoidTorchComponent, ComponentStartup>(OnComponentStartup);
        SubscribeLocalEvent<VoidTorchComponent, AfterInteractEvent>(OnAfterInteract);
        SubscribeLocalEvent<VoidTorchComponent, ListViewItemSelectedMessage>(OnCultistSelected);
    }

    private void OnComponentStartup(Entity<VoidTorchComponent> torch, ref ComponentStartup args)
    {
        _appearance.SetData(torch, GenericCultVisuals.State, true);
    }

    private void OnAfterInteract(Entity<VoidTorchComponent> torch, ref AfterInteractEvent args)
    {
        if (args.Handled
            || !args.CanReach
            || !HasComp<BloodCultistComponent>(args.User)
            || HasComp<BloodCultDeconvertComponent>(args.User)
            || torch.Comp.Charges <= 0
            || args.Target is not { } target
            || !HasComp<ItemComponent>(target))
            return;

        var cultistsQuery = EntityQueryEnumerator<BloodCultistComponent>();
        var cultist = new List<ListViewSelectorEntry>();
        while (cultistsQuery.MoveNext(out var cultistUid, out _))
        {
            if (cultistUid == args.User)
                continue;

            var metaData = MetaData(cultistUid);
            var entry = new ListViewSelectorEntry(cultistUid.ToString(),
                metaData.EntityName,
                metaData.EntityDescription);

            cultist.Add(entry);
        }

        if (cultist.Count == 0)
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-rune-no-targets"), args.User, args.User);
            args.Handled = true;
            return;
        }

        torch.Comp.TargetItem = target;
        _ui.SetUiState(torch.Owner, ListViewSelectorUiKey.Key, new ListViewSelectorState(cultist));
        _ui.TryToggleUi(torch.Owner, ListViewSelectorUiKey.Key, args.User);
        args.Handled = true;
    }

    private void OnCultistSelected(Entity<VoidTorchComponent> torch, ref ListViewItemSelectedMessage args)
    {
        if (!HasComp<BloodCultistComponent>(args.Actor)
            || HasComp<BloodCultDeconvertComponent>(args.Actor)
            || !_actionBlocker.CanInteract(args.Actor, torch)
            || torch.Comp.Charges <= 0)
            return;

        _ui.CloseUi(torch.Owner, ListViewSelectorUiKey.Key, args.Actor);

        var item = torch.Comp.TargetItem;
        torch.Comp.TargetItem = null;

        if (!EntityUid.TryParse(args.SelectedItem.Id, out var target)
            || !Exists(target)
            || TerminatingOrDeleted(target)
            || !HasComp<BloodCultistComponent>(target)
            || item is not { } itemUid
            || !Exists(itemUid)
            || TerminatingOrDeleted(itemUid)
            || _container.IsEntityInContainer(itemUid)
            || !_interaction.InRangeUnobstructed(args.Actor, itemUid))
            return;

        var targetTransform = Transform(target);

        _transform.SetCoordinates(itemUid, targetTransform.Coordinates);
        _hands.TryPickupAnyHand(target, itemUid);

        _audio.PlayPvs(torch.Comp.TeleportSound, torch);

        torch.Comp.Charges--;
        if (torch.Comp.Charges == 0)
            _appearance.SetData(torch, GenericCultVisuals.State, false);
    }
}
