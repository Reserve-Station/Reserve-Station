// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared.Alert;
using Robust.Shared.Prototypes;

namespace Content.Shared._Reserve.Antags.BloodCult.Empower;

[RegisterComponent]
public sealed partial class BloodCultEmpoweredComponent : Component
{
    /// <summary>
    /// Multiplier applied to damage from drawing and using runes.
    /// </summary>
    [DataField]
    public float RuneDamageMultiplier = 0.5f;

    /// <summary>
    /// Multiplier applied to rune drawing time.
    /// </summary>
    [DataField]
    public float RuneTimeMultiplier = 0.5f;

    /// <summary>
    /// Increases the amount of spells cultists can prepare at once.
    /// </summary>
    [DataField]
    public int ExtraSpells = 3;

    /// <summary>
    /// Default duration of the empowered buff after leaving cult tiles.
    /// </summary>
    [DataField]
    public TimeSpan DefaultTime = TimeSpan.FromSeconds(20);

    [DataField]
    public float NearbyCultTileRadius = 1f;

    [DataField]
    public string CultTile = "BloodCultFloor";

    [DataField]
    public ProtoId<AlertPrototype> EmpoweredAlert = "BloodCultEmpowered";

    [ViewVariables(VVAccess.ReadOnly)]
    public TimeSpan TimeRemaining = TimeSpan.FromSeconds(20);
}
