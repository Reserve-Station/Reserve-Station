// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Server._Reserve.Holoparasites;

/// <summary>
/// Enables self-manifestation and recall on the four syndicate guardian variants.
/// </summary>
[RegisterComponent]
public sealed partial class ReserveGuardianComponent : Component
{
    [DataField] public bool AllowSelfManifest = true;
    public EntityUid? PermissionAction;
    public EntityUid? PermissionHost;
}

public sealed class GuardianLinkedToHostEvent(EntityUid host) : EntityEventArgs
{
    public readonly EntityUid Host = host;
}

public sealed class GuardianUnlinkedFromHostEvent(EntityUid host) : EntityEventArgs
{
    public readonly EntityUid Host = host;
}

public sealed class GuardianReturnedToHostEvent : EntityEventArgs;
