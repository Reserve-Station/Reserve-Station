using Content.Shared.StatusIcon;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._Shitcode.Heretic.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class HereticMinionComponent : Component
{
    [DataField, AutoNetworkedField]
    public EntityUid? BoundHeretic;

    // Reserve start: Trauma heretic
    [DataField, AutoNetworkedField]
    public int MinionId;

    [DataField]
    public EntityUid? CreationRitual;
    // Reserve end

    [DataField, ViewVariables(VVAccess.ReadOnly)]
    // Reserve start: Trauma heretic
    public ProtoId<FactionIconPrototype> MasterIcon { get; set; } = "GhoulHereticMaster";

    [DataField, ViewVariables(VVAccess.ReadOnly)]
    public ProtoId<FactionIconPrototype> GhoulIcon { get; set; } = "GhoulFaction";
    // Reserve end
}
