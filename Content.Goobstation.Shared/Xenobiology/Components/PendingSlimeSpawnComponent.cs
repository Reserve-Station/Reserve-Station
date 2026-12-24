// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
namespace Content.Goobstation.Shared.Xenobiology.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class PendingSlimeSpawnComponent : Component
{
    [DataField]
    public EntProtoId BasePrototype = "MobSlimeXenobioBaby";

    [DataField]
    public ProtoId<BreedPrototype> Breed = "GreyMutation";

    // Container fills can move the marker after MapInit, before its queued deletion.
    public EntityUid? SpawnedSlime; // Reserve edit: Trauma Xenobio
}
