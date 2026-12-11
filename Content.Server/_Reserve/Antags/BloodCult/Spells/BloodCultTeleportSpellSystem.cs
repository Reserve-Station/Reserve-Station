// Based on wwdpublic (White Dream) Blood Cult
using Content.Server._Reserve.Antags.BloodCult.Runes;
using Content.Server._Reserve.Antags.BloodCult.Runes.Teleport;
using Content.Server.DoAfter;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.Runes.Components;
using Content.Shared._Reserve.Antags.BloodCult.Spells;
using Content.Shared._White.ListViewSelector;
using Content.Shared.DoAfter;
using Robust.Server.Audio;
using Robust.Server.GameObjects;

namespace Content.Server._Reserve.Antags.BloodCult.Spells;

public sealed class BloodCultTeleportSpellSystem : EntitySystem
{
    [Dependency] private readonly AudioSystem _audio = default!;
    [Dependency] private readonly BloodCultRuneSystem _bloodCultRune = default!;
    [Dependency] private readonly CultRuneTeleportSystem _runeTeleport = default!;
    [Dependency] private readonly DoAfterSystem _doAfter = default!;
    [Dependency] private readonly TransformSystem _transform = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<BloodCultTeleportEvent>(OnTeleport);
        SubscribeLocalEvent<BloodCultSpellsHolderComponent, ListViewItemSelectedMessage>(OnTeleportRuneSelected);
        SubscribeLocalEvent<BloodCultistComponent, TeleportActionDoAfterEvent>(OnTeleportDoAfter);
    }

    private void OnTeleport(BloodCultTeleportEvent ev)
    {
        if (ev.Handled
            || !TryComp<BloodCultSpellsHolderComponent>(ev.Performer, out var holder)
            || !_runeTeleport.TryGetTeleportRunes(ev.Performer, out var runes))
            return;

        holder.PendingTeleportTarget = ev.Target;
        holder.PendingTeleportDuration = ev.DoAfterDuration;

        _ui.SetUiState(ev.Performer, ListViewSelectorUiKey.Key, new ListViewSelectorState(runes));
        _ui.TryToggleUi(ev.Performer, ListViewSelectorUiKey.Key, ev.Performer);
        ev.Handled = true;
    }

    private void OnTeleportRuneSelected(
        Entity<BloodCultSpellsHolderComponent> ent,
        ref ListViewItemSelectedMessage args)
    {
        if (args.Actor != ent.Owner || !HasComp<BloodCultistComponent>(args.Actor))
            return;

        _ui.CloseUi(ent.Owner, ListViewSelectorUiKey.Key, args.Actor);

        var target = ent.Comp.PendingTeleportTarget;
        var duration = ent.Comp.PendingTeleportDuration;
        ent.Comp.PendingTeleportTarget = null;

        if (target is not { } targetUid
            || !Exists(targetUid)
            || TerminatingOrDeleted(targetUid)
            || !HasComp<BloodCultistComponent>(targetUid))
            return;

        if (!EntityUid.TryParse(args.SelectedItem.Id, out var runeUid)
            || !Exists(runeUid)
            || TerminatingOrDeleted(runeUid)
            || !HasComp<CultRuneTeleportComponent>(runeUid))
            return;

        var teleportDoAfter = new TeleportActionDoAfterEvent
        {
            Rune = GetNetEntity(runeUid)
        };
        var doAfterArgs = new DoAfterArgs(EntityManager, ent.Owner, duration, teleportDoAfter, targetUid, targetUid)
        {
            BreakOnMove = true,
            AttemptFrequency = AttemptFrequency.EveryTick,
            DistanceThreshold = 3.5f
        };

        _doAfter.TryStartDoAfter(doAfterArgs);
    }

    private void OnTeleportDoAfter(Entity<BloodCultistComponent> user, ref TeleportActionDoAfterEvent ev)
    {
        if (ev.Cancelled || ev.Handled || ev.Target is not { } target || !Exists(target) || TerminatingOrDeleted(target))
            return;

        var rune = GetEntity(ev.Rune);
        if (!Exists(rune) || TerminatingOrDeleted(rune) || !HasComp<CultRuneTeleportComponent>(rune))
            return;

        ev.Handled = true;
        _audio.PlayPvs(ev.TeleportOutSound, target);

        _bloodCultRune.StopPulling(target);
        _transform.SetCoordinates(target, Transform(rune).Coordinates);

        _audio.PlayPvs(ev.TeleportInSound, rune);
    }
}
