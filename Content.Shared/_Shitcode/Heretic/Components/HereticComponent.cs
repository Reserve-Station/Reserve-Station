// SPDX-FileCopyrightText: 2026 Space Station 14 Contributors
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Heretic;

using Content.Goobstation.Common.Heretic;
using Content.Shared._Reserve.Heretic.Events;
using Content.Shared.Dataset;
using Content.Shared.Heretic.Prototypes;
using Content.Shared.Objectives.Components;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Content.Shared.Store;
using Content.Shared.Tag;
using Robust.Shared.Audio;
using Robust.Shared.Containers;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared.Heretic;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class HereticComponent : Component
{
    public override bool SessionSpecific => true;

    [DataField]
    public List<ProtoId<HereticKnowledgePrototype>> BaseKnowledge = new()
    {
        "BreakOfDawn",
        "HeartbeatOfMansus",
        "AmberFocus",
        "LivingHeart",
        "CodexCicatrix",
        "CloakOfShadow",
        // Reserve start: Trauma base knowledge
        "FeastOfOwls",
        "PhylacteryOfDamnation",
        // Reserve end
    };

    // Reserve start: entity-based ritual container
    [ViewVariables]
    public Container RitualContainer = default!;

    [DataField, AutoNetworkedField]
    public EntityUid? ChosenRitual;
    // Reserve end

    /// <summary>
    ///     Contains the list of targets that are eligible for sacrifice.
    /// </summary>
    [DataField, AutoNetworkedField]
    public List<SacrificeTargetData> SacrificeTargets = new();

    /// <summary>
    ///     How much targets can a heretic have?
    /// </summary>
    [DataField, AutoNetworkedField]
    public int MaxTargets = 5; // Reserve: 6 -> 5

    // hardcoded paths because i hate it
    // "Ash", "Lock", "Flesh", "Void", "Blade", "Rust"
    /// <summary>
    ///     Indicates a path the heretic is on.
    /// </summary>
    [DataField, AutoNetworkedField]
    public HereticPath? CurrentPath; // Reserve: string? -> HereticPath?

    /// <summary>
    ///     Indicates a stage of a path the heretic is on. 0 is no path, 10 is ascension
    /// </summary>
    [DataField, AutoNetworkedField]
    public int PathStage;

    [DataField, AutoNetworkedField]
    public bool Ascended;

    [DataField, AutoNetworkedField]
    public bool CanAscend = true;

    [DataField]
    public SoundSpecifier? InfluenceGainSound = new SoundCollectionSpecifier("bloodCrawl");

    [DataField] // Reserve: mansus grasp proto field
    public EntProtoId MansusGraspProto = "TouchSpellMansus";

    [DataField]
    public LocId InfluenceGainBaseMessage = "influence-base-message";

    [DataField]
    public int InfluenceGainTextFontSize = 22;

    [DataField]
    public ProtoId<LocalizedDatasetPrototype> InfluenceGainMessages = "InfluenceGainMessages"; // Reserve: use LocalizedDatasetPrototype

    [DataField]
    public List<EntProtoId<ObjectiveComponent>> AllObjectives = new()
    {
        "HereticKnowledgeObjective",
        "HereticSacrificeObjective",
        "HereticSacrificeHeadObjective",
    };

    // Reserve start: Trauma progression, drafts, blade break, aura, passive level
    [DataField, AutoNetworkedField]
    public bool ObjectivesCompleted;

    /// <summary>
    /// Events raised when on new body when mind gets transferred to it
    /// </summary>
    [DataField, NonSerialized]
    public List<HereticKnowledgeEvent> KnowledgeEvents = new();

    /// <summary>
    /// Minions summoned by this heretic
    /// </summary>
    [DataField]
    public HashSet<EntityUid> Minions = new();

    [DataField]
    public Dictionary<ProtoId<StoreCategoryPrototype>, int> SideKnowledgeDrafts = new();

    [DataField]
    public int SideDraftChoiceAmount = 3;

    [DataField]
    public float LockBladeBreakKnowledgeAmount = 10f;

    [DataField, AutoNetworkedField]
    public float KnowledgeTracker;

    [ViewVariables]
    public bool CanBreakBlade => PathStage < 7 && PassiveLevel < 2 && !Ascended &&
                                 KnowledgeTracker < LockBladeBreakKnowledgeAmount;

    [ViewVariables]
    public bool ShouldShowAura => CurrentPath != HereticPath.Lock && (Ascended || CanAscend && !CanBreakBlade);

    [DataField]
    public LocId BreakBladeAbilityLostMessage = "heretic-blade-break-ability-lost-message";

    [DataField]
    public LocId AuraVisibleMessage = "heretic-aura-message";

    [DataField]
    public LocId AuraVisibleMessageImmediate = "heretic-aura-message-immediate";

    [DataField]
    public TimeSpan AuraDelayTime = TimeSpan.FromMinutes(1);

    [DataField]
    public EntProtoId HideAuraStatusEffect = "HideHereticAuraStatusEffect";

    [DataField]
    public int SacrificeTracker;

    [DataField]
    public int MaxSacrificeInfluenceSpawn = 3;

    [DataField]
    public bool IsActive = true;

    [DataField, AutoNetworkedField]
    public int PassiveLevel;
    // Reserve end
}

// Reserve start: Trauma sacrifice target data and HereticPath enum
[DataRecord, Serializable, NetSerializable]
public sealed partial class SacrificeTargetData
{
    public NetEntity Entity;

    public string Name = string.Empty;

    public SacrificeTargetType Type;
}

[Serializable, NetSerializable]
public enum SacrificeTargetType : byte
{
    None,
    Security,
    Command,
}

[Serializable, NetSerializable]
public enum HereticPath : byte
{
    Ash,
    Void,
    Flesh,
    Rust,
    Blade,
    Lock,
    Cosmos,
}
// Reserve end

[Serializable, NetSerializable]
public enum InfusedBladeVisuals
{
    Infused,
}
