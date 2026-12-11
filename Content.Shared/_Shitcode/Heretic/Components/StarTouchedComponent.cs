using Robust.Shared.GameStates;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._Shitcode.Heretic.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class StarTouchedComponent : Component
{
    [DataField]
    public float TickInterval = 0.2f;

    [DataField]
    /* Reserve: removed
    public float Range = 8f;

    [DataField]
    */
    public bool ApplyEffects;

    [ViewVariables(VVAccess.ReadWrite)]
    public float Accumulator;
}
