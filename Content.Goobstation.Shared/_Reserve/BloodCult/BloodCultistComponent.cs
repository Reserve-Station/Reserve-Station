// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Mind;
using Content.Shared.StatusIcon;

namespace Content.Goobstation.Shared._Reserve.BloodCult;

/// <summary>
/// Component added to blood cultists and the leader.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class BloodCultistComponent : Component
{
    public override bool SessionSpecific => true;

    [DataField]
    public float HolyConvertTime = 15f;

    [DataField]
    public int MaximumAllowedEmpowers = 4;

    [DataField]
    public Color? OriginalEyeColor;

    [DataField]
    public EntityUid? SpellsMenuAction;
}
