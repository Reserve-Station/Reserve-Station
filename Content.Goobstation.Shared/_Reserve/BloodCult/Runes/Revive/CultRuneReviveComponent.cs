// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
namespace Content.Goobstation.Shared._Reserve.BloodCult.Runes.Revive;

[RegisterComponent, NetworkedComponent]
public sealed partial class CultRuneReviveComponent : Component
{
    [DataField]
    public float ReviveRange = 0.5f;

    /// <summary>
    /// Number of sacrifices needed for 1 revival.
    /// </summary>
    [DataField]
    public int ChargesUsed = 3;
}
