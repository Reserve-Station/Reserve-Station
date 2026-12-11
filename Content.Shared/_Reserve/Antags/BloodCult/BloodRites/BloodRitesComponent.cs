// Based on wwdpublic (White Dream) Blood Cult
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.DoAfter;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._Reserve.Antags.BloodCult.BloodRites;

[RegisterComponent]
public sealed partial class BloodRitesComponent : Component
{
    /// <summary>
    /// Ratio applied to calculate the blood amount to regenerate blood in someone.
    /// </summary>
    [DataField]
    public float BloodRegenerationRatio = 0.1f;

    /// <summary>
    /// Ratio applied to calculate the blood cost to heal yourself.
    /// </summary>
    [DataField]
    public float SelfHealRatio = 2f;

    /// <summary>
    /// Amount of blood extracted from a person when using Blood Rites on them.
    /// </summary>
    [DataField]
    public FixedPoint2 BloodExtractionAmount = 30f;

    /// <summary>
    /// Time required to extract blood from something with a bloodstream.
    /// </summary>
    [DataField]
    public TimeSpan BloodExtractionTime = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Amount of blood consumed on healing.
    /// </summary>
    [DataField]
    public FixedPoint2 HealingCost = 40;

    /// <summary>
    /// Amount of damage healed per use.
    /// </summary>
    [DataField]
    public FixedPoint2 TotalHealing = 20;

    [DataField]
    public float PuddleConsumeRadius = 1.5f;

    [DataField]
    public FixedPoint2 OrbExtractionAmount = 50f;

    [DataField]
    public SoundSpecifier BloodRitesAudio = new SoundPathSpecifier(
        new ResPath("/Audio/_Reserve/Effects/BloodCult/rites.ogg"),
        AudioParams.Default.WithVolume(-3));

    [DataField]
    public Dictionary<EntProtoId, float> Crafts = new()
    {
        ["BloodOrb"] = 50,
        ["BloodSpear"] = 300,
        ["BloodBoltBarrage"] = 500,
    };
}

[Serializable, NetSerializable]
public enum BloodRitesUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public sealed class BloodRitesUiState(Dictionary<EntProtoId, float> crafts, FixedPoint2 storedBlood)
    : BoundUserInterfaceState
{
    public Dictionary<EntProtoId, float> Crafts = crafts;
    public FixedPoint2 StoredBlood = storedBlood;
}

[Serializable, NetSerializable]
public sealed class BloodRitesMessage(EntProtoId selectedProto) : BoundUserInterfaceMessage
{
    public EntProtoId SelectedProto = selectedProto;
}

[Serializable, NetSerializable]
public sealed partial class BloodRitesExtractDoAfterEvent : SimpleDoAfterEvent;
