// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Actions;
using Content.Shared.Actions.Components;
using Content.Shared.ActionBlocker;
using Content.Shared.DoAfter;
using Content.Shared.Popups;
using Content.Goobstation.Shared._Reserve.BloodCult.Deconvert;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes.Teleport;
using Content.Goobstation.Shared.Teleportation.Systems;
using Content.Shared._Goobstation.Wizard.Teleport;
using Robust.Shared.Audio.Systems;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Spells;

public sealed partial class BloodCultTeleportSpellSystem : EntitySystem
{
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private CultRuneTeleportSystem _runeTeleport = default!;
    [Dependency] private BloodCultSpellsSystem _spells = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private TeleportSystem _teleport = default!;

    [SubscribeLocalEvent]
    private void OnTeleport(Entity<CultTeleportActionComponent> ent, ref BloodCultTeleportEvent ev)
    {
        var user = ev.Performer;
        if (ev.Handled || !_runeTeleport.TryGetTeleportRunes(out var runes, user))
            return;

        ent.Comp.Target = ev.Target;

        var action = ev.Action; // action stores the UI
        _ui.SetUiState(action.Owner, WizardTeleportUiKey.Key, new WizardTeleportState(runes, null) { CloseOnSelection = false });
        _ui.TryToggleUi(action.Owner, WizardTeleportUiKey.Key, user);
        // not handled so the action lasts until it's selected
    }

    [SubscribeLocalEvent]
    private void OnTeleportRuneSelected(Entity<CultTeleportActionComponent> ent, ref WizardTeleportLocationSelectedMessage args)
    {
        var duration = TimeSpan.FromSeconds(4);
        var user = args.Actor;
        var key = WizardTeleportUiKey.Key;
        if (!_ui.IsUiOpen(ent.Owner, key, user))
            return;

        if (!TryGetEntity(args.Location, out var runeUid) || runeUid is not { } rune
            || !CanCast(ent, user, ent.Comp.Target, rune))
        {
            _popup.PopupEntity(Loc.GetString("cult-teleport-selection-unavailable"), user, user);
            return;
        }

        var ev = new TeleportActionDoAfterEvent();
        var doAfterArgs = new DoAfterArgs(EntityManager, user, duration, ev, ent, target: ent.Comp.Target, used: rune)
        {
            DistanceThreshold = null, // the rune may be far away...
            BlockDuplicate = true
        };
        if (_doAfter.TryStartDoAfter(doAfterArgs) && !TerminatingOrDeleted(ent))
            _ui.CloseUi(ent.Owner, key, user);
    }

    [SubscribeLocalEvent]
    private void OnTeleportDoAfter(Entity<CultTeleportActionComponent> ent, ref TeleportActionDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled || args.Target is not {} target || args.Used is not { } rune)
            return;

        if (!CanCast(ent, args.User, target, rune))
            return;
        var coords = Transform(rune).Coordinates;
        if (!_teleport.Teleport(target, coords, ent.Comp.TeleportInSound, ent.Comp.TeleportOutSound, user: args.User))
            return;
        _spells.ConsumePreparedSpell(ent.Owner);
        args.Handled = true;
    }

    private bool CanCast(Entity<CultTeleportActionComponent> ent, EntityUid user, EntityUid target, EntityUid rune)
        => TryComp<ActionComponent>(ent, out var action) && action.AttachedEntity == user
            && !TerminatingOrDeleted(target) && _runeTeleport.CanTeleportTo(user, rune)
            && _cult.GetRule(user) is { } rule && _cult.GetRule(target)?.Owner == rule.Owner
            && _blocker.CanConsciouslyPerformAction(user) && _blocker.CanSpeak(user)
            && !HasComp<BloodCultDeconvertComponent>(user)
            && TryComp<TargetActionComponent>(ent, out var targetAction)
            && Transform(user).Coordinates.TryDistance(EntityManager, Transform(target).Coordinates, out var distance)
            && (targetAction.Range <= 0 || distance <= targetAction.Range);
}
