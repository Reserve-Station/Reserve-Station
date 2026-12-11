// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._Goobstation.Heretic.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class SilverMaelstromComponent : Component
{
    public override bool SessionSpecific => true;

    // Reserve start: Trauma heretic
    [DataField]
    public EntProtoId Status = "SilverMaelstromStatusEffect";
    // Reserve end

    // Reserve start: Trauma heretic
    [DataField]
    public float ExtraDamageMultiplier = 0.5f;

    [DataField]
    public float LifestealHealMultiplier = 0.25f;
    // Reserve end
}
