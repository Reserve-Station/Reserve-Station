// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Damage;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Constructs.ArtificerHeal;

/// <summary>
/// Stores what damage types artificer should heal.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class ArtificerHealComponent : Component
{
    [DataField(required: true)]
    public DamageSpecifier Damage;
}
