// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.JobListings;

/// <summary>
/// A component attached to the mind of an uplink owner.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class UplinkOwnerComponent : Component
{
    /// <summary>
    /// The remote entities that access this uplink.
    /// These include PDA, uplink implant, etc.
    /// </summary>
    [DataField, AutoNetworkedField]
    public List<EntityUid> Remotes = new();
}
