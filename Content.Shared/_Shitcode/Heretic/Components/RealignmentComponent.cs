// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._Shitcode.Heretic.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class RealignmentComponent : Component
{
    [DataField]
    public EntProtoId RealignmentStatus = "RealignmentStatusEffect"; // Reserve: Trauma heretic
}
