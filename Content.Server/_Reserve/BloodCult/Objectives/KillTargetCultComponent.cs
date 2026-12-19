// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
namespace Content.Server._Reserve.BloodCult.Objectives;

[RegisterComponent, Access(typeof(KillTargetCultSystem))]
public sealed partial class KillTargetCultComponent : Component
{
    [DataField(required: true)]
    public LocId Title;

    [DataField]
    public EntityUid? Target;

    /// <summary>
    /// The cult rule that assigned this objective.
    /// </summary>
    [DataField]
    public EntityUid? Rule;
}
