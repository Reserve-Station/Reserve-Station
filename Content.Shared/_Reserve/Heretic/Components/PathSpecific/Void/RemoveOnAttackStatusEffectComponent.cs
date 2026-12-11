using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Components.PathSpecific.Void;

[RegisterComponent, NetworkedComponent]
public sealed partial class RemoveOnAttackStatusEffectComponent : Component
{
    /// <summary>
    /// If effect was added recently (below threshold) this effect won't be removed on attack
    /// </summary>
    [DataField]
    public TimeSpan RemoveThreshold;
}
