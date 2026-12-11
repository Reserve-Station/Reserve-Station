using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Components.Side;

[RegisterComponent, NetworkedComponent]
public sealed partial class MansusGraspUpgradeComponent : Component
{
    [DataField]
    public ComponentRegistry AddedComponents = new();
}
