// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
namespace Content.Goobstation.Shared._Reserve.BloodCult.Spells;

/// <summary>
/// Action component for all cult spells.
/// Requires that you can speak for actions to be performed.
/// Prevents using them on targets with nullrod by default.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class CultSpellComponent : Component
{
    /// <summary>
    /// If true will ignore nullrod.
    /// </summary>
    [DataField]
    public bool BypassProtection;
}
