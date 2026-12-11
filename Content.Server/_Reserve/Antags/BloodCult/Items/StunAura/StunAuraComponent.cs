// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared._Reserve.Antags.BloodCult.Items.BaseAura;
using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.Antags.BloodCult.Items.StunAura;

[RegisterComponent]
public sealed partial class StunAuraComponent : BaseAuraComponent
{
    [DataField]
    public float StaminaDamage = 40f;

    [DataField]
    public TimeSpan KnockdownDuration = TimeSpan.FromSeconds(5);

    [DataField]
    public TimeSpan ParalyzeDuration = TimeSpan.FromSeconds(16);

    [DataField]
    public TimeSpan MuteDuration = TimeSpan.FromSeconds(16);

    [DataField]
    public EntProtoId FlashEffect = "SanguineFlashEffect";
}
