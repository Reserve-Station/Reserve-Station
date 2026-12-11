using Content.Shared.Heretic;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Components.Side;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class HereticCombatMarkOnMeleeHitComponent : Component
{
    [DataField, AutoNetworkedField]
    public HereticPath NextPath = HereticPath.Ash;
}
