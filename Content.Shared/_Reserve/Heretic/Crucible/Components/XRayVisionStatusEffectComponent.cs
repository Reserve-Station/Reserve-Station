using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Crucible.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class XRayVisionStatusEffectComponent : Component
{
    [DataField, AutoNetworkedField]
    public bool ShouldRemoveFov = true;
}
