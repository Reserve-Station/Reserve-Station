// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.JobListings;

/// <summary>
/// Component which points to a remote job listings entity.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class RemoteJobListingsComponent : Component
{
    /// <summary>
    /// The entity with the job listings.
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid JobListings;
}
