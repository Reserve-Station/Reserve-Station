// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared.EntityEffects;
using JetBrains.Annotations;
using Robust.Shared.Prototypes;

namespace Content.Shared._Reserve.EntityEffects.Effects;

/// <summary>
/// Purifies a Blood Cultist after prolonged exposure to Holy Water, deconverting them.
/// </summary>
[UsedImplicitly]
public sealed partial class BloodCultPurifyEvil : EntityEffectBase<BloodCultPurifyEvil>
{
    [DataField]
    public float Amplitude = 10.0f;

    [DataField]
    public float Frequency = 4.0f;

    [DataField]
    public TimeSpan Time = TimeSpan.FromSeconds(60.0f);

    [DataField]
    public TimeSpan UpdateTime = TimeSpan.FromSeconds(1.0f);

    [DataField]
    public TimeSpan ProgressReductionRate = TimeSpan.FromSeconds(4.0f);

    public override string? EntityEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
    {
        return Loc.GetString("reagent-effect-guidebook-purify-evil");
    }
}
