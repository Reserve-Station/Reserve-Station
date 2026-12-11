using Robust.Shared.GameStates;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.Shared._Reserve.BloodSplatter;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class BloodSplatterOnLandComponent : Component
{
    [DataField]
    public EntProtoId Decal = "DecalSpawnerBloodSplatters";

    [DataField, AutoNetworkedField]
    public Color Color = Color.Red;

    [DataField]
    public bool DeleteEntity = true;
}
