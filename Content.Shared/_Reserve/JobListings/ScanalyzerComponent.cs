// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Objectives;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Reserve.JobListings;

/// <summary>
/// Component on a tool given to progtot traitors to scan grand theft items.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ScanalyzerComponent : Component
{
    /// <summary>
    /// The grand theft item that this scanalyzer is attuned for.
    /// </summary>
    [DataField, AutoNetworkedField]
    public ProtoId<StealTargetGroupPrototype>? StealTarget;

    /// <summary>
    /// If this scanalyzer has already been used.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool Used;

    /// <summary>
    /// How long it takes to scan.
    /// </summary>
    [DataField]
    public TimeSpan ScanDuration;
}
