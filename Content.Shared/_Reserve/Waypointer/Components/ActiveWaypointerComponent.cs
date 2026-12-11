using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Reserve.Waypointer.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, Virtual]
public partial class ActiveWaypointerComponent : Component
{
    public override bool SessionSpecific => true;

    [DataField, AutoNetworkedField]
    public EntityUid? ActionEntity;

    [DataField]
    public EntProtoId ActionProtoId = "ActionManageWaypointers";

    [DataField, AutoNetworkedField]
    public Dictionary<ProtoId<WaypointerPrototype>, bool>? WaypointerProtoIds;

    [DataField, AutoNetworkedField]
    public bool Active = true;

    [DataField]
    public ResPath RadialMenuIconPath = new("_Reserve/Markers/Waypointers/waypointer_action.rsi");
}
