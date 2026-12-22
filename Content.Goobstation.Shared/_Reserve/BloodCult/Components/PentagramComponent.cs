// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
namespace Content.Goobstation.Shared._Reserve.BloodCult.Components;

/// <summary>
/// Added to all cultists when the cult reaches CultStage.Pentagram.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class PentagramComponent : Component
{
    [DataField]
    public ResPath RsiPath = new("/Textures/_Reserve/BloodCult/Effects/pentagram.rsi");

    [DataField]
    public string[] States =
    [
        "halo1",
        "halo2",
        "halo3",
        "halo4",
        "halo5",
        "halo6"
    ];
}
