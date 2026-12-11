// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Objectives.Components;
using Content.Shared.Objectives;
using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.JobListings;

/// <summary>
/// Generates side jobs for stealing a grand theft item based on a list of steal target group prototypes.
/// </summary>
[RegisterComponent]
public sealed partial class StealSideJobGeneratorComponent : Component
{
    /// <summary>
    /// The base side job prototype which is spawned and then modified for each target.
    /// </summary>
    [DataField]
    public EntProtoId<StealConditionComponent> Proto;

    /// <summary>
    /// The steal target groups available for generation.
    /// </summary>
    [DataField]
    public List<ProtoId<StealTargetGroupPrototype>> Targets = new();
}
