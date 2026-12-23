// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Cuffs.Components;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Popups;
using Content.Goobstation.Shared.Teleportation.Systems;
using Content.Shared._Goobstation.Wizard.Teleport;
using System.Linq;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Runes.Summon;

public sealed partial class CultRuneSummonSystem : EntitySystem
{
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private CultRuneSystem _rune = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private TeleportSystem _teleport = default!;
    [Dependency] private SharedAudioSystem _audio = default!;

    [SubscribeLocalEvent]
    private void OnSummonRuneInvoked(Entity<CultRuneSummonComponent> rune, ref RuneInvokeEvent args)
    {
        var runeUid = rune.Owner;
        if (_ui.IsUiOpen(runeUid, WizardTeleportUiKey.Key))
            return;

        if (_net.IsClient)
            return; // client can't predict cultists outside of pvs range sorry

        var cultistsQuery = EntityQueryEnumerator<BloodCultistComponent>();
        var warps = new List<WizardWarp>();
        while (cultistsQuery.MoveNext(out var cultistUid, out _))
        {
            if (!_cult.IsCultist(cultistUid) || _cult.GetRule(cultistUid)?.Owner != _cult.GetRule(rune)?.Owner
                || args.Invokers.Any(ent => ent.Owner == cultistUid))
                continue;

            var metaData = MetaData(cultistUid);
            var netEnt = GetNetEntity(cultistUid, metaData);
            warps.Add(new(netEnt, metaData.EntityName));
        }

        var user = args.User;
        if (warps.Count == 0)
        {
            args.Popup = Loc.GetString("cult-rune-no-targets");
            return;
        }

        _ui.SetUiState(runeUid, WizardTeleportUiKey.Key, new WizardTeleportState(warps, null) { CloseOnSelection = false });
        args.Handled = _ui.TryOpenUi(runeUid, WizardTeleportUiKey.Key, user);
    }

    [SubscribeLocalEvent]
    private void OnCultistSelected(Entity<CultRuneSummonComponent> ent, ref WizardTeleportLocationSelectedMessage args)
    {
        // The list is server-generated and may have changed since the window opened.
        if (_net.IsClient)
            return;

        var user = args.Actor;
        if (!_ui.IsUiOpen(ent.Owner, WizardTeleportUiKey.Key, user)
            || !_rune.CanInvokeRune(ent, user)
            || !TryComp<CultRuneComponent>(ent, out var runeComp)
            || !TryGetEntity(args.Location, out var targetUid) || targetUid is not { } target
            || TerminatingOrDeleted(target) || !_cult.IsCultist(target)
            || _cult.GetRule(target)?.Owner != _cult.GetRule(ent)?.Owner)
            return;

        var invokers = _cult.GetRuneInvokers(ent, runeComp.RuneActivationRange);
        if (!invokers.Any(x => x.Owner == user) || invokers.Any(x => x.Owner == target))
            return;

        if (invokers.Count < runeComp.RequiredInvokers)
        {
            _popup.PopupEntity(Loc.GetString("cult-rune-more-invokers",
                ("count", runeComp.RequiredInvokers - invokers.Count)), ent, user);
            return;
        }

        // client will predict never being cuffed due to PVS but it's very unlikely to worry about
        if (TryComp(target, out CuffableComponent? cuffable) && cuffable.CuffedHandCount > 0)
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-summon-cuffed"), ent, user);
            return;
        }

        var source = Transform(target).Coordinates;
        var destination = Transform(ent).Coordinates;
        if (!_teleport.Teleport(target, destination, user: user, predicted: false))
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-summon-blocked"), ent, user);
            return;
        }

        _audio.PlayPvs(ent.Comp.TeleportSound, source);
        _audio.PlayPvs(ent.Comp.TeleportSound, destination);
        _ui.CloseUi(ent.Owner, WizardTeleportUiKey.Key, user);
    }
}
