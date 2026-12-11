using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._Shitcode.Heretic.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class FleshSurgeryComponent : Component // Reserve: Trauma heretic
{
    [DataField]
    public TimeSpan Delay = TimeSpan.FromSeconds(1);

    [DataField]
    public float AreaHealRange = 7f; // Reserve: Trauma heretic

    [DataField]
    public EntProtoId KnitFleshEffect = "KnitFleshEffect"; // Reserve: Trauma heretic

    [DataField]
    public TimeSpan MaxAreaCooldown = TimeSpan.FromSeconds(40); // Reserve: Trauma heretic
}
