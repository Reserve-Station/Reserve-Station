using Robust.Shared.GameStates;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Reserve.Antags.BloodCult.BloodCultist;

/// <summary>
/// Tracks progressive Blood Cult deconversion triggered by Holy Water.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class BloodCultDeconvertComponent : Component
{
    public override bool SessionSpecific => true;

    [DataField, AutoNetworkedField]
    public TimeSpan DeconversionTime = TimeSpan.FromSeconds(60);

    [DataField, AutoNetworkedField]
    public TimeSpan DeconversionStartTime;

    [DataField, AutoNetworkedField]
    public TimeSpan DeconversionEndTime;

    [DataField]
    public TimeSpan UpdateTime = TimeSpan.FromSeconds(1);

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField, AutoNetworkedField]
    public TimeSpan NextUpdate;

    [DataField]
    public TimeSpan ProgressReductionRate = TimeSpan.FromSeconds(4);

    [DataField]
    public float JitterAmplitude = 10f;

    [DataField]
    public float JitterFrequency = 4f;
}
