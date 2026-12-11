using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Components.PathSpecific.Ash;

[RegisterComponent, NetworkedComponent]
public sealed partial class ScorchedMantleComponent : Component
{
    [DataField]
    public EntProtoId ActionProto = "ActionHereticScorchedMantleToggleFlames";

    [DataField]
    public EntityUid? Action;

    [DataField]
    public float FireStackIncreaseMultiplier = 2f;
}
