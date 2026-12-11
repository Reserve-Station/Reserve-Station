// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Reserve.JobListings;

/// <summary>
/// A component attached to an uplink implant to let it open the job board via an action.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class JobListingsImplantComponent : Component
{
    /// <summary>
    /// Action granted when implanted with a linked job board.
    /// </summary>
    [DataField(required: true)]
    public EntProtoId Action;

    [DataField, AutoNetworkedField]
    public EntityUid? StoredAction;
}
