// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared.Chat;

namespace Content.Shared._Reserve.Antags.BloodCult.Items.BaseAura;

public abstract partial class BaseAuraComponent : Component
{
    [DataField]
    public string? Speech;

    [DataField]
    public InGameICChatType ChatType = InGameICChatType.Whisper;
}
