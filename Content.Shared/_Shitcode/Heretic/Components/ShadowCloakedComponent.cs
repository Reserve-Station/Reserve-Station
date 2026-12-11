using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._Shitcode.Heretic.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class ShadowCloakedComponent : Component
{
    /* Reserve: removed
    [ViewVariables]
    public bool WasVisible = true;

    */
    [DataField]
    public EntProtoId ShadowCloakEntity = "ShadowCloakEntity";
}
