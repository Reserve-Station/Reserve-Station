// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._Goobstation.Heretic.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class EldritchInfluenceDrainerComponent : Component
{
    [DataField]
    public float Time = 8f;

    [DataField]
    /* Reserve: removed
    public float KnowledgePerInfluence = 2f;

    [DataField]
    */
    public bool Hidden;
}
