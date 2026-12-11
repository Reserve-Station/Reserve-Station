using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Rituals;

[RegisterComponent, NetworkedComponent]
public sealed partial class HereticRitualRaiserComponent : Component
{
    /// <summary>
    /// Used for events to heretic ritual events to store their results for other methods to use
    /// </summary>
    [DataField, NonSerialized]
    public Dictionary<string, object> Blackboard = new();

    public HereticRitualRaiser Raiser = default!;
}
