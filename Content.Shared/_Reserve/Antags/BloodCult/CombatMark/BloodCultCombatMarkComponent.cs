using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;
using Robust.Shared.Utility;

namespace Content.Shared._Reserve.Antags.BloodCult.CombatMark;

/// <summary>
/// Mark applied to victims hit by the Blood Cult stun aura.
/// Triggered when hit by a cult item, dealing heavy stamina damage and muting the victim.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class BloodCultCombatMarkComponent : BaseSpriteOverlayComponent
{
    [DataField]
    public TimeSpan Duration = TimeSpan.FromSeconds(15);

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoNetworkedField, AutoPausedField]
    public TimeSpan DisappearTime;

    [DataField]
    public float StaminaDamage = 60f;

    [DataField]
    public TimeSpan MuteDuration = TimeSpan.FromSeconds(16);

    [DataField]
    public SoundSpecifier? TriggerSound = new SoundPathSpecifier("/Audio/_Goobstation/Heretic/repulse.ogg");

    [DataField]
    public override SpriteSpecifier? Sprite { get; set; } =
        new SpriteSpecifier.Rsi(new("_Reserve/BloodCult/Effects/mark.rsi"), "cult-mark");

    public override Enum Key { get; set; } = BloodCultCombatMarkKey.Key;
}

public enum BloodCultCombatMarkKey : byte
{
    Key,
}
