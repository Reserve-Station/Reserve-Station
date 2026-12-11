using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Crucible.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class XRayVisionStatusEffectComponent : Component
{
    [DataField]
    public bool ShouldRemoveFov = true;
}
