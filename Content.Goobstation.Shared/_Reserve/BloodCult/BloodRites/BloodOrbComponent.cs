// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.FixedPoint;

namespace Content.Goobstation.Shared._Reserve.BloodCult.BloodRites;

/// <summary>
/// Stores blood that can be drained by blood rites
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class BloodOrbComponent : Component
{
    /// <summary>
    /// Total blood stored in the orb.
    /// </summary>
    [DataField, AutoNetworkedField]
    public FixedPoint2 StoredBlood;
}
