// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Localization;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
namespace Content.Goobstation.Shared._Reserve.BloodCult.Dispel;

/// <summary>
/// Lets this entity be dispelled by a cultist using a ritual dagger.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class BloodCultDispelComponent : Component
{
    [DataField(required: true)]
    public LocId Text;
}
