// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
namespace Content.Goobstation.Shared._Reserve.BloodCult.Components;

/// <summary>
/// Lets a cultist transmute this item into a cult one with the Twisted Construction action.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class TwistedConstructionTargetComponent : Component
{
    [DataField(required: true)]
    public EntProtoId ReplacementProto;

    [DataField]
    public TimeSpan DoAfterDelay = TimeSpan.FromSeconds(2);
}
