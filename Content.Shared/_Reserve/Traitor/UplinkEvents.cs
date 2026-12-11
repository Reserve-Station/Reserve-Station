// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Shared._Reserve.Traitor;

/// <summary>
/// Raised when a new uplink is created.
/// </summary>
/// <param name="User">The entity that owns the uplink, such as the traitor's physical body.</param>
/// <param name="Uplink">The entity that represents the uplink itself. Contains the store.</param>
/// <param name="Host">The entity the uplink is originally hosted in at first. Most likely a PDA or implant.</param>
[ByRefEvent]
public record struct UplinkCreatedEvent(EntityUid User, EntityUid Uplink, EntityUid Host);

/// <summary>
/// Event broadcast when a pre-existing uplink is linked to a new host.
/// </summary>
/// <param name="Uplink">The entity that represents the uplink itself. Contains the store.</param>
/// <param name="Host">The new host. Could be an implant.</param>
[ByRefEvent]
public record struct UplinkRelinkedEvent(EntityUid Uplink, EntityUid Host, EntityUid Mind);
