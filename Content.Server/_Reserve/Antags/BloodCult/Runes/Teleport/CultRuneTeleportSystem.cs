// Based on wwdpublic (White Dream) Blood Cult
using Content.Server.Popups;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.Runes.Components;
using Content.Shared._Reserve.Antags.BloodCult.UI;
using Content.Shared._White.ListViewSelector;
using Content.Shared.ActionBlocker;
using Robust.Server.Audio;
using Robust.Server.GameObjects;

namespace Content.Server._Reserve.Antags.BloodCult.Runes.Teleport;

public sealed class CultRuneTeleportSystem : EntitySystem
{
    [Dependency] private readonly ActionBlockerSystem _actionBlocker = default!;
    [Dependency] private readonly AudioSystem _audio = default!;
    [Dependency] private readonly BloodCultRuneSystem _bloodCultRune = default!;
    [Dependency] private readonly TransformSystem _transform = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CultRuneTeleportComponent, AfterRunePlaced>(OnAfterRunePlaced);
        SubscribeLocalEvent<CultRuneTeleportComponent, NameSelectedMessage>(OnNameSelected);
        SubscribeLocalEvent<CultRuneTeleportComponent, InvokeRuneEvent>(OnTeleportRuneInvoked);
        SubscribeLocalEvent<CultRuneTeleportComponent, ListViewItemSelectedMessage>(OnTeleportRuneSelected);
    }

    private void OnAfterRunePlaced(Entity<CultRuneTeleportComponent> rune, ref AfterRunePlaced args)
    {
        _ui.OpenUi(rune.Owner, NameSelectorUiKey.Key, args.User);
    }

    private void OnNameSelected(Entity<CultRuneTeleportComponent> rune, ref NameSelectedMessage args)
    {
        if (!HasComp<BloodCultistComponent>(args.Actor)
            || HasComp<BloodCultDeconvertComponent>(args.Actor)
            || !_actionBlocker.CanInteract(args.Actor, rune))
            return;

        var name = args.Name.Trim();
        if (name.Length > 32)
            name = name[..32];

        rune.Comp.Name = name;
    }

    private void OnTeleportRuneInvoked(Entity<CultRuneTeleportComponent> rune, ref InvokeRuneEvent args)
    {
        var runeUid = rune.Owner;
        if (_ui.IsUiOpen(runeUid, ListViewSelectorUiKey.Key))
        {
            args.Cancel();
            return;
        }

        if (!TryGetTeleportRunes(args.User, out var runes, runeUid))
        {
            args.Cancel();
            return;
        }

        _ui.SetUiState(runeUid, ListViewSelectorUiKey.Key, new ListViewSelectorState(runes));
        _ui.TryToggleUi(runeUid, ListViewSelectorUiKey.Key, args.User);
    }

    private void OnTeleportRuneSelected(Entity<CultRuneTeleportComponent> origin, ref ListViewItemSelectedMessage args)
    {
        if (!HasComp<BloodCultistComponent>(args.Actor)
            || HasComp<BloodCultDeconvertComponent>(args.Actor)
            || !_actionBlocker.CanInteract(args.Actor, origin))
            return;

        _ui.CloseUi(origin.Owner, ListViewSelectorUiKey.Key, args.Actor);

        if (!EntityUid.TryParse(args.SelectedItem.Id, out var destination)
            || destination == origin.Owner
            || !Exists(destination)
            || TerminatingOrDeleted(destination)
            || !HasComp<CultRuneTeleportComponent>(destination))
            return;

        var teleportTargets = _bloodCultRune.GetTargetsNearRune(origin, origin.Comp.TeleportGatherRange);
        var destinationTransform = Transform(destination);

        foreach (var target in teleportTargets)
        {
            _bloodCultRune.StopPulling(target);
            _transform.SetCoordinates(target, destinationTransform.Coordinates);
        }

        _audio.PlayPvs(origin.Comp.TeleportOutSound, origin);
        _audio.PlayPvs(origin.Comp.TeleportInSound, destination);
    }

    public bool TryGetTeleportRunes(EntityUid user, out List<ListViewSelectorEntry> runes, EntityUid? runeUid = null)
    {
        var runeQuery = EntityQueryEnumerator<CultRuneTeleportComponent>();
        runes = new List<ListViewSelectorEntry>();
        while (runeQuery.MoveNext(out var targetRune, out var teleportRune))
        {
            if (targetRune == runeUid)
                continue;

            var label = string.IsNullOrWhiteSpace(teleportRune.Name)
                ? Loc.GetString("blood-cult-rune-teleport-default-label")
                : teleportRune.Name;
            var entry = new ListViewSelectorEntry(targetRune.ToString(), label);
            runes.Add(entry);
        }

        if (runes.Count != 0)
            return true;

        _popup.PopupEntity(Loc.GetString("blood-cult-rune-teleport-not-found"), user, user);
        return false;
    }
}
