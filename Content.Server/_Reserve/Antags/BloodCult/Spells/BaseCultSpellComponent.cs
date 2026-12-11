// Based on wwdpublic (White Dream) Blood Cult
namespace Content.Server._Reserve.Antags.BloodCult.Spells;

[RegisterComponent]
public sealed partial class BaseCultSpellComponent : Component
{
    /// <summary>
    ///     If true will ignore protection like mindshield or holy magic.
    /// </summary>
    [DataField]
    public bool BypassProtection;
}
