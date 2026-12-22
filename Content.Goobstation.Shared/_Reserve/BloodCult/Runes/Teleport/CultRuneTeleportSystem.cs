// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Goobstation.Shared._Reserve.BloodCult.UI;
using Content.Goobstation.Shared.Teleportation.Systems;
using Content.Shared._Goobstation.Wizard.Teleport;
using Content.Shared.Popups;
using Robust.Shared.Audio.Systems;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Runes.Teleport;

public sealed partial class CultRuneTeleportSystem : EntitySystem
{
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private CultRuneSystem _runeSystem = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private TeleportSystem _teleport = default!;

    [SubscribeLocalEvent]
    private void OnRunePlaced(Entity<CultRuneTeleportComponent> rune, ref RunePlacedEvent args)
    {
        _ui.OpenUi(rune.Owner, NameSelectorUiKey.Key, args.User);
    }

    [SubscribeLocalEvent]
    private void OnNameSelected(Entity<CultRuneTeleportComponent> rune, ref NameSelectedMessage args)
    {
        if (!CanUseRune(rune, args.Actor))
            return;
        var name = args.Name.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 64 || name == rune.Comp.Name)
            return;

        rune.Comp.Name = name;
        Dirty(rune);
    }

    [SubscribeLocalEvent]
    private void OnTeleportRuneInvoked(Entity<CultRuneTeleportComponent> rune, ref RuneInvokeEvent args)
    {
        var uid = rune.Owner;
        if (string.IsNullOrEmpty(rune.Comp.Name))
        {
            _ui.OpenUi(rune.Owner, NameSelectorUiKey.Key, args.User);
            args.Handled = true;
            return;
        }

        var key = WizardTeleportUiKey.Key;
        var user = args.User;
        if (_ui.IsUiOpen(uid, key, user))
        {
            args.Handled = true;
            return;
        }
        if (!TryGetTeleportRunes(out var runes, user, uid))
        {
            args.Popup = Loc.GetString("cult-teleport-not-found");
            return;
        }

        _ui.SetUiState(uid, key, new WizardTeleportState(runes, null) { CloseOnSelection = false });
        args.Handled = _ui.TryOpenUi(uid, key, user);
    }

    [SubscribeLocalEvent]
    private void OnTeleportRuneSelected(Entity<CultRuneTeleportComponent> ent, ref WizardTeleportLocationSelectedMessage args)
    {
        var user = args.Actor;
        var key = WizardTeleportUiKey.Key;
        if (!_ui.IsUiOpen(ent.Owner, key, user)
            || !CanUseRune(ent, user) || !TryGetEntity(args.Location, out var destUid)
            || destUid is not { } dest || dest == ent.Owner || !CanTeleportTo(user, dest))
            return;

        var targets = _cult.GetMobsNearRune(ent, ent.Comp.TeleportGatherRange);
        var coords = Transform(dest).Coordinates;

        var moved = false;
        foreach (var target in targets)
            moved |= _teleport.Teleport(target, coords, user: user);

        if (!moved)
        {
            _popup.PopupEntity(Loc.GetString("cult-teleport-no-travelers"), ent, user);
            return;
        }

        _audio.PlayPredicted(ent.Comp.TeleportOutSound, ent, user);
        _audio.PlayPredicted(ent.Comp.TeleportInSound, coords, user);
        _ui.CloseUi(ent.Owner, key, user);
    }

    private bool CanUseRune(EntityUid rune, EntityUid user)
        => _runeSystem.CanInvokeRune(rune, user)
            && TryComp<CultRuneComponent>(rune, out var comp)
            && Transform(user).Coordinates.TryDistance(EntityManager, Transform(rune).Coordinates, out var distance)
            && distance <= comp.RuneActivationRange;

    public bool CanTeleportTo(EntityUid user, EntityUid rune)
        => !TerminatingOrDeleted(rune) && _cult.IsCultist(user)
            && _cult.GetRule(user) is { } rule && _cult.GetRule(rune)?.Owner == rule.Owner
            && TryComp<CultRuneTeleportComponent>(rune, out var comp) && !string.IsNullOrEmpty(comp.Name);

    public bool TryGetTeleportRunes(out List<WizardWarp> runes, EntityUid user, EntityUid? exclude = null)
    {
        runes = new List<WizardWarp>();
        var query = EntityQueryEnumerator<CultRuneTeleportComponent>();
        while (query.MoveNext(out var rune, out var comp))
        {
            if (rune == exclude || !CanTeleportTo(user, rune))
                continue;

            runes.Add(new(GetNetEntity(rune), comp.Name));
        }

        return runes.Count != 0;
    }
}
