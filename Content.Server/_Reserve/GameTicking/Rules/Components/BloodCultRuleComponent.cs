// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Starlight.CollectiveMind;
using Content.Shared.NPC.Prototypes;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.GameTicking.Rules.Components;

[RegisterComponent]
public sealed partial class BloodCultRuleComponent : Component
{
    [DataField]
    public ProtoId<NpcFactionPrototype> NanoTrasenFaction = "NanoTrasen";

    [DataField]
    public ProtoId<NpcFactionPrototype> BloodCultFaction = "GeometerOfBlood";

    [DataField]
    public ProtoId<CollectiveMindPrototype> CollectiveMindChannel = "BloodCult";

    [DataField]
    public EntProtoId HarvesterPrototype = "MobConstructHarvester";

    [DataField]
    public Color EyeColor = Color.FromHex("#f80000");

    [DataField]
    public int ReviveCharges = 3;

    [DataField]
    public int ShuttleCurseCharges = 3;

    [DataField]
    public int RedEyeThreshold = 5;

    [DataField]
    public int PentagramThreshold = 8;

    [DataField]
    public int RendingRunePlacementsAmount = 3;

    [ViewVariables(VVAccess.ReadOnly)]
    public bool LeaderSelected;

    /// <summary>
    /// If no rending rune markers were placed on the map, players will be able to place these runes anywhere on the map
    /// but no more than <see cref="RendingRunePlacementsAmount">total available</see>.
    /// </summary>
    [DataField]
    public bool EmergencyMarkersMode;

    public int EmergencyMarkersCount;

    /// <summary>
    /// The Mind EntityUid of the crew member who should be sacrificed.
    /// </summary>
    [ViewVariables(VVAccess.ReadOnly)]
    public EntityUid? OfferingTarget;

    /// <summary>
    /// Set to true when the offering target is sacrificed on an offering rune (or if no valid target exists).
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    public bool TargetSacrificed;

    public TimeSpan NextTargetCheck;

    [ViewVariables(VVAccess.ReadOnly)]
    public EntityUid? CultLeader;

    [ViewVariables(VVAccess.ReadOnly)]
    public CultStage Stage = CultStage.Start;

    public CultWinCondition WinCondition = CultWinCondition.Draw;

    [ViewVariables]
    public int TotalConversions;

    [ViewVariables]
    public int TotalSacrifices;

    public List<Entity<BloodCultistComponent>> Cultists = new();
}

public enum CultWinCondition : byte
{
    Draw,
    Win,
    Failure
}

public enum CultStage : byte
{
    Start,
    RedEyes,
    Pentagram
}

public sealed class BloodCultNarsieSummoned : EntityEventArgs;
