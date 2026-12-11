// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared.DoAfter;
using Robust.Shared.Prototypes;

namespace Content.Shared._Reserve.Antags.BloodCult.Spells;

[RegisterComponent]
public sealed partial class BloodCultSpellsHolderComponent : Component
{
    [DataField]
    public int DefaultMaxSpells = 1;

    [DataField]
    public TimeSpan SpellCreationTime = TimeSpan.FromSeconds(2);

    [DataField]
    public List<EntProtoId> AvailableSpells = new()
    {
        "ActionBloodCultStun",
        "ActionBloodCultTeleport",
        "ActionBloodCultEmp",
        "ActionBloodCultShadowShackles",
        "ActionBloodCultTwistedConstruction",
        "ActionBloodCultSummonCombatEquipment",
        "ActionBloodCultSummonRitualDagger",
        "ActionBloodCultBloodRites",
    };

    [ViewVariables(VVAccess.ReadOnly)]
    public List<EntityUid> SelectedSpells = new();

    [ViewVariables]
    public int MaxSpells;

    public DoAfterId? DoAfterId;

    /// <summary>
    /// Since radial selector menu doesn't carry per-mode metadata, toggles between adding and removing spells.
    /// </summary>
    public bool AddSpellsMode = true;

    [ViewVariables]
    public EntityUid? PendingTeleportTarget;

    [ViewVariables]
    public TimeSpan PendingTeleportDuration = TimeSpan.FromSeconds(2);
}
