using Robust.Shared.GameStates;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Reserve.Heretic.Components.Side;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class HereticMadnessMaskComponent : Component
{
    [DataField, AutoNetworkedField]
    public bool IsActive = true;

    [DataField]
    public TimeSpan UpdateDelay = TimeSpan.FromSeconds(0.5);

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan NextUpdate;

    [DataField]
    public float MaxRange = 8f;

    [DataField]
    public float DistFearModifier = 2f;

    [DataField]
    public float ViewFearModifier = 3f;

    [DataField]
    public float MaxFear = 5f;

    [DataField]
    public TimeSpan NonHereticToggleFlahsDuration = TimeSpan.FromSeconds(10);
}
