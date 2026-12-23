// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Server.Ghost;
using Content.Server.EUI;
using Content.Shared.Mind;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes.Revive;
using Robust.Shared.Player;

namespace Content.Server._Reserve.BloodCult.Runes;

public sealed partial class ServerCultRuneReviveSystem : CultRuneReviveSystem
{
    [Dependency] private EuiManager _eui = default!;

    protected override void OpenReturnEui(Entity<MindComponent> mind, ICommonSession session)
    {
        // mfw like 5 different things have to keep doing this slop :)
        _eui.OpenEui(new ReturnToBodyEui(mind, Mind, Player), session);
    }
}
