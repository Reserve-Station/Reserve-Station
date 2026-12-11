using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Components.PathSpecific.Lock;

/// <summary>
/// Item that allows lock heretics to trap doors
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class SerpentclaveComponent : Component
{
    [DataField]
    public TimeSpan DoAfterTime = TimeSpan.FromSeconds(1.5);
}
