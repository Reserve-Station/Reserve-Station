// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Chat;
using Content.Shared.DoAfter;
using Content.Shared.Popups;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes.Rending;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Player;

namespace Content.Server._Reserve.BloodCult.Runes;

public sealed partial class CultRuneRendingSystem : EntitySystem
{
    [Dependency] private BloodCultAreaSystem _area = default!;
    [Dependency] private CultRuneSystem _runeSystem = default!;
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedChatSystem _chat = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;

    [SubscribeLocalEvent]
    private void OnRendingRunePlaced(Entity<CultRuneRendingComponent> rune, ref RunePlacedEvent args)
    {
        var message = Loc.GetString("cult-rending-drawing-finished", ("area", args.Area is { } area ? _area.GetAreaName(area) : Name(rune)));

        _chat.DispatchGlobalAnnouncement(message,
            Loc.GetString("blood-cult-title"),
            true,
            rune.Comp.FinishedDrawingAudio,
            Color.DarkRed);
    }

    [SubscribeLocalEvent]
    private void OnRendingRuneInvoked(Entity<CultRuneRendingComponent> rune, ref RuneInvokeEvent args)
    {
        var user = args.User;
        if (_cult.GetRule(rune) is not { } rule || rule.Comp.NarSieSummoned || !_cult.TargetKilled(rune))
        {
            args.Popup = Loc.GetString("cult-rending-target-first");
            return;
        }

        if (rune.Comp.Active || HasActiveRendingRune(rule.Owner))
        {
            args.Popup = Loc.GetString("cult-rending-already-summoning");
            return;
        }

        var ev = new RendingRuneDoAfter();
        var argsDoAfterEvent = new DoAfterArgs(EntityManager, user, rune.Comp.SummonTime, ev, eventTarget: rune)
        {
            BreakOnMove = true
        };

        // Set the active state before starting: an instant do-after re-enters SpawnNarSie.
        rune.Comp.Active = true;
        if (!_doAfter.TryStartDoAfter(argsDoAfterEvent))
        {
            rune.Comp.Active = false;
            Dirty(rune);
            args.Popup = Loc.GetString("cult-rending-cancelled");
            return;
        }

        args.Handled = true;
        // Don't start audio or an animation if the ritual has already completed.
        if (!rune.Comp.Active)
            return;
        Dirty(rune);

        _chat.DispatchGlobalAnnouncement(Loc.GetString("cult-rending-started"),
            Loc.GetString("blood-cult-title"),
            false,
            colorOverride: Color.DarkRed);

        _appearance.SetData(rune.Owner, RendingRuneVisuals.Active, true);
        rune.Comp.AudioEntity =
            _audio.PlayGlobal(rune.Comp.SummonAudio, Filter.Broadcast(), false, AudioParams.Default.WithLoop(true))?.Entity;
    }

    private bool HasActiveRendingRune(EntityUid rule)
    {
        var query = EntityQueryEnumerator<CultRuneRendingComponent>();
        while (query.MoveNext(out var uid, out var rending))
        {
            if (rending.Active && _cult.GetRule(uid)?.Owner == rule)
                return true;
        }

        return false;
    }

    [SubscribeLocalEvent]
    private void OnRendingShutdown(Entity<CultRuneRendingComponent> rune, ref ComponentShutdown args)
    {
        // Global looping audio is not attached to the rune and outlives its deletion.
        rune.Comp.AudioEntity = _audio.Stop(rune.Comp.AudioEntity);
    }

    [SubscribeLocalEvent]
    private void SpawnNarSie(Entity<CultRuneRendingComponent> rune, ref RendingRuneDoAfter args)
    {
        if (args.Handled || !rune.Comp.Active)
            return;

        args.Handled = true;
        rune.Comp.Active = false;
        Dirty(rune);
        rune.Comp.AudioEntity = _audio.Stop(rune.Comp.AudioEntity);
        _appearance.SetData(rune, RendingRuneVisuals.Active, false);

        if (args.Cancelled || !_runeSystem.CanCompleteRune(rune, args.User)
            || _cult.GetRule(rune) is not { } rule || rule.Comp.NarSieSummoned || !rule.Comp.TargetSacrificed)
        {
            _chat.DispatchGlobalAnnouncement(Loc.GetString("cult-rending-prevented"),
                Loc.GetString("blood-cult-title"),
                false,
                colorOverride: Color.DarkRed);
            return;
        }

        // GG
        var ev = new BloodCultNarsieSummonedEvent(args.User);
        RaiseLocalEvent(ref ev);
        PredictedSpawnAtPosition(rune.Comp.NarsiePrototype, Transform(rune).Coordinates);
    }
}
