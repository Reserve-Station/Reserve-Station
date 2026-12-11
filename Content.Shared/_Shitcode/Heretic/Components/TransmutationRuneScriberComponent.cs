// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._Goobstation.Heretic.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class TransmutationRuneScriberComponent : Component
{
    [DataField]
    public float? Time; // Reserve: Trauma heretic

    [DataField]
    public EntProtoId? RuneDrawingEntity; // Reserve: Trauma heretic
}
