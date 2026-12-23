// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
namespace Content.Goobstation.Shared._Reserve.BloodCult;

/// <summary>
/// Given to the blood cult leader for icons.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class BloodCultLeaderComponent : Component
{
    public override bool SessionSpecific => true;
}
