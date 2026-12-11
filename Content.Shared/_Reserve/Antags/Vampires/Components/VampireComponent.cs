// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Chemistry.Reagent;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Reserve.Antags.Vampires.Components;

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState, AutoGenerateComponentPause]

public sealed partial class VampireComponent : Component
{
    /// <summary>
    /// Chosen vampire class prototype id, once selected.
    /// </summary>
    [DataField, AutoNetworkedField]
    public string? ChosenClassId;

    /// <summary>
    /// Default abilities, they will be added at start.
    /// </summary>
    [DataField]
    public List<EntProtoId> BaseVampireActions = new()
    {
        "ActionVampireToggleFangs",
        "ActionVampireGlare",
        "ActionVampireRejuvenateI",
        "ActionVampireCreateLair"
    };

    /// <summary>
    /// Core action ids that systems need to manage explicitly.
    /// </summary>
    [DataField]
    public EntProtoId ClassSelectActionId = "ActionClassSelectId";

    [DataField]
    public EntProtoId CreateLairActionId = "ActionVampireCreateLair";

    [DataField]
    public EntProtoId TeleportLairActionId = "ActionVampireTeleportLair";

    [DataField, AutoNetworkedField]
    public EntityUid? Lair;

    [DataField]
    public List<EntProtoId> RejuvenateActions = new()
    {
        "ActionVampireRejuvenateI",
        "ActionVampireRejuvenateII"
    };

    /// <summary>
    /// Lifetime total blood drunk. Used for unlocking abilities.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int TotalBlood = 0;

    /// <summary>
    /// Total blood drunk by this vampire, used for blood cost calculations.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int DrunkBlood = 0;

    /// <summary>
    /// Determines whether the fangs are extended or not.
    /// </summary>
    [ViewVariables(VVAccess.ReadOnly), DataField, AutoNetworkedField]
    public bool FangsExtended = false;

    public float SipAmount = 10f;

    /// <summary>
    /// Current blood fullness used instead of normal food needs.
    /// </summary>
    [ViewVariables(VVAccess.ReadOnly), DataField, AutoNetworkedField]
    public float BloodFullness = 90f;

    /// <summary>
    /// Max amount of blood which can be drained from one person.
    /// </summary>
    [DataField]
    public float MaxBloodFullness = 200f;

    /// <summary>
    /// Decay rate per second for blood fullness.
    /// </summary>
    public float FullnessDecayPerSecond = 0.15f;

    /// <summary>
    /// When <see cref="BloodFullness"/> is empty, apply a strong movement slowdown.
    /// </summary>
    [DataField]
    public float StarvationWalkSpeedModifier = 0.2f;
    [DataField]
    public float StarvationSprintSpeedModifier = 0.2f;

    /// <summary>
    /// When <see cref="BloodFullness"/> is empty, drain this much <see cref="DrunkBlood"/> per second.
    /// </summary>
    [DataField]
    public int StarvationDrunkBloodDrainPerSecond = 2;

    /// <summary>
    /// Action entities of the vampire, used as ActionId -> EntityUid.
    /// </summary>
    public Dictionary<EntProtoId, EntityUid> ActionEntities = new();

    /// <summary>
    /// Determines whether the vampire is drinking at the moment
    /// </summary>
    public bool IsDrinking = false;

    /// <summary>
    /// tracking how much blood was drunk from each target.
    /// </summary>
    public Dictionary<EntityUid, int> BloodDrunkFromTargets = new();

    /// <summary>
    /// Humanoid victims that counted towards progression when they were bitten (had a mind at that moment).
    /// Used for full power, so a victim still counts if their player leaves the body later.
    /// </summary>
    public HashSet<EntityUid> ProgressionVictims = new();

    public int MaxBloodPerTarget = 200;
    public EntityUid? SpawnedClaws = null;
    [DataField]
    public int ClassSelectThreshold = 150;
    [DataField]
    public int ActionRefreshThreshold = 5;

    [DataField]
    public TimeSpan HolyTickDelay = TimeSpan.FromSeconds(2);

    [DataField]
    public float HolyPlaceRange = 8f;

    [DataField]
    public ProtoId<ReagentPrototype> HolyWaterReagentId = "Holywater";
    [AutoPausedField]
    public TimeSpan NextHolyWaterTick = TimeSpan.Zero;
    public TimeSpan NextHolyPlaceTick = TimeSpan.Zero;
    public TimeSpan NextHolyPlacePopup = TimeSpan.Zero;

    [ViewVariables(VVAccess.ReadOnly)]
    public int LastRefreshedBloodLevel = -1;

    [ViewVariables(VVAccess.ReadOnly), DataField, AutoNetworkedField]
    public bool FullPower = false;

    [ViewVariables(VVAccess.ReadOnly), DataField, AutoNetworkedField]
    public int UniqueHumanoidVictims = 0;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoNetworkedField]
    [AutoPausedField]
    public TimeSpan NextUpdate;

    [DataField]
    public TimeSpan UpdateDelay = TimeSpan.FromSeconds(1);

    [DataField, AutoNetworkedField]
    public int Nullification = 0;

    [DataField]
    public int MaxNullification = 120;

    [DataField]
    public int NullificationBlockThreshold = 100;

    [DataField]
    public int NullRodNullification = 20;

    [DataField]
    public int HolyWaterNullification = 5;

    [DataField, AutoNetworkedField]
    public bool InHolyPlace = false;

    [DataField]
    public int NightVisionBloodThreshold = 500;

    [ViewVariables(VVAccess.ReadOnly), DataField]
    public bool NightVisionGranted = false;

    [DataField]
    public TimeSpan GarlicCooldown = TimeSpan.FromSeconds(20);

    [AutoPausedField]
    public TimeSpan NextGarlicTime = TimeSpan.Zero;
}

[RegisterComponent]
public sealed partial class ShadowSnareBlindMarkerComponent : Component { }

[RegisterComponent]
public sealed partial class ShadowSnareEnsnareComponent : Component
{
    [DataField]
    public EntityUid Victim;
}
