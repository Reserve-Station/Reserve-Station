using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared._Reserve.InteQ;

[RegisterComponent]
public sealed partial class InteQLanguageManualComponent : Component
{
    [DataField]
    public int RemainingUses = 2;
}

[Serializable, NetSerializable]
public sealed partial class InteQLanguageManualDoAfterEvent : SimpleDoAfterEvent;
