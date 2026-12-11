using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Robust.Shared.Map;

namespace Content.Shared._Reserve.Heretic.Components.StatusEffects;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CrucibleSoulStatusEffectComponent : Component
{
    [DataField, AutoNetworkedField]
    public EntityCoordinates? Coords;
}
