// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared.Actions;
using Content.Shared.Chat;
using Content.Shared.DoAfter;
using Content.Shared.StatusEffect;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Reserve.Antags.BloodCult.Spells;

public interface IBloodCultSpeakSpell
{
    LocId? Speech { get; }
    InGameICChatType ChatType { get; }
}

public sealed partial class BloodCultTeleportEvent : EntityTargetActionEvent, IBloodCultSpeakSpell
{
    [DataField]
    public float Range = 5;

    [DataField]
    public TimeSpan DoAfterDuration = TimeSpan.FromSeconds(2);

    [DataField]
    public LocId? Speech { get; set; }

    [DataField]
    public InGameICChatType ChatType { get; set; } = InGameICChatType.Whisper;
}

public sealed partial class BloodCultEmpEvent : InstantActionEvent, IBloodCultSpeakSpell
{
    [DataField]
    public float Range = 4;

    [DataField]
    public float EnergyConsumption = 1000;

    [DataField]
    public float Duration = 20;

    [DataField]
    public LocId? Speech { get; set; }

    [DataField]
    public InGameICChatType ChatType { get; set; } = InGameICChatType.Whisper;
}

public sealed partial class BloodCultTwistedConstructionEvent : EntityTargetActionEvent, IBloodCultSpeakSpell
{
    [DataField]
    public LocId? Speech { get; set; }

    [DataField]
    public InGameICChatType ChatType { get; set; } = InGameICChatType.Whisper;
}

public sealed partial class SummonEquipmentEvent : InstantActionEvent, IBloodCultSpeakSpell
{
    /// <summary>
    /// Slot - EntProtoId
    /// </summary>
    [DataField]
    public Dictionary<string, EntProtoId> Prototypes = new();

    [DataField]
    public LocId? Speech { get; set; }

    [DataField]
    public bool Force { get; set; } = true;

    [DataField]
    public InGameICChatType InvokeChatType = InGameICChatType.Whisper;

    public InGameICChatType ChatType => InvokeChatType;
}

public sealed partial class BloodSpearRecalledEvent : InstantActionEvent;

public sealed partial class PhaseShiftEvent : InstantActionEvent
{
    [DataField]
    public TimeSpan Duration = TimeSpan.FromSeconds(5);

    [DataField]
    public ProtoId<StatusEffectPrototype> StatusEffectId = "BloodCultPhaseShifted";
}

[Serializable, NetSerializable]
public sealed partial class TwistedConstructionDoAfterEvent : SimpleDoAfterEvent;

[Serializable, NetSerializable]
public sealed partial class CreateSpellDoAfterEvent : SimpleDoAfterEvent
{
    public EntProtoId ActionProtoId;
}

[Serializable, NetSerializable]
public sealed partial class TeleportActionDoAfterEvent : SimpleDoAfterEvent
{
    public NetEntity Rune;
    public SoundPathSpecifier TeleportInSound = new("/Audio/_Reserve/Effects/BloodCult/veilin.ogg");
    public SoundPathSpecifier TeleportOutSound = new("/Audio/_Reserve/Effects/BloodCult/veilout.ogg");
}

public sealed partial class SpeakOnAuraUseEvent(EntityUid user) : EntityEventArgs
{
    public EntityUid User = user;
}
