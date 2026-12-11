using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Components.Side;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class AreaGraspEffectComponent : Component
{
    [DataField, AutoNetworkedField]
    public float Size;

    [DataField, AutoNetworkedField]
    public TimeSpan SpawnTime = TimeSpan.Zero;

    [DataField]
    public float FadeTime = 0.5f;

    [DataField]
    public Color EffectColor = Color.FromHex("#e88cff");
}
