using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._Shitcode.Heretic.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState] // Reserve: Trauma heretic
public sealed partial class HereticCosmicMarkComponent : Component
{
    [DataField, AutoNetworkedField] // Reserve: Trauma heretic
    public EntityUid? CosmicDiamondUid;
    // Reserve start: Trauma heretic

    [DataField, AutoNetworkedField]
    public int PassiveLevel;
    // Reserve end

    [DataField]
    public EntProtoId CosmicDiamond = "EffectCosmicDiamond";

    [DataField]
    public EntProtoId CosmicCloud = "EffectCosmicCloud";
    /* Reserve: removed

    [DataField]
    public TimeSpan ParalyzeTime = TimeSpan.FromSeconds(2);
    */
}
