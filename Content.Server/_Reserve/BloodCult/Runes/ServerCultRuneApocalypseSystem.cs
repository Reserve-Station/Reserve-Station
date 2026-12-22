// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Server.GameTicking;
using Content.Shared.Emp;
using Content.Shared.Popups;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes.Apocalypse;
using Robust.Shared.Player;
using Robust.Shared.Random;
using System.Linq;

namespace Content.Server._Reserve.BloodCult.Runes.Apocalypse;

public sealed partial class ServerCultRuneApocalypseSystem : CultRuneApocalypseSystem
{
    [Dependency] private ISharedPlayerManager _player = default!;
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private CultRuneSystem _runes = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private GameTicker _ticker = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedEmpSystem _emp = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    // the player scaling can't be predicted
    [SubscribeLocalEvent]
    private void OnDoAfter(Entity<CultRuneApocalypseComponent> ent, ref ApocalypseRuneDoAfter args)
    {
        if (args.Handled || !ent.Comp.Active)
            return;

        ent.Comp.Active = false;
        Dirty(ent);
        args.Handled = true;
        if (args.Cancelled || ent.Comp.Used)
            return;

        if (!_runes.CanCompleteRune(ent, args.User) || _cult.GetRule(ent) is not { } rule)
        {
            _popup.PopupEntity(Loc.GetString("cult-rune-failed"), ent, args.User);
            return;
        }

        var cultRule = rule.Comp;
        ent.Comp.Used = true;
        Dirty(ent);
        _appearance.SetData(ent, ApocalypseRuneVisuals.Used, true);

        _emp.EmpPulse(_transform.GetMapCoordinates(ent),
            ent.Comp.EmpRange,
            ent.Comp.EmpEnergyConsumption,
            ent.Comp.EmpDuration);

        foreach (var guaranteedEvent in ent.Comp.GuaranteedEvents)
        {
            _ticker.StartGameRule(guaranteedEvent);
        }

        var requiredCultistsThreshold = MathF.Floor(_player.PlayerCount * ent.Comp.CultistsThreshold);
        var totalCultists = cultRule.Cultists.Count + cultRule.Constructs.Count;
        if (totalCultists >= requiredCultistsThreshold || ent.Comp.PossibleEvents.Count == 0)
            return;

        var (randomEvent, repeatTimes) = _random.Pick(ent.Comp.PossibleEvents);
        for (var i = 0; i < repeatTimes; i++)
        {
            _ticker.StartGameRule(randomEvent);
        }
    }
}
