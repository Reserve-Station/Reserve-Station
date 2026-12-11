using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared._Goobstation.Heretic.Systems;
using Content.Shared._Reserve.Heretic.Systems.PathSpecific.Blade;
using Robust.Shared.Audio;

namespace Content.Shared._Reserve.Heretic.Components.PathSpecific.Blade;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class SacramentsOfPowerComponent : BaseSpriteOverlayComponent
{
    [DataField, AutoNetworkedField]
    public SacramentsState State = SacramentsState.Opening;

    [DataField, AutoNetworkedField]
    public HashSet<EntityUid> IgnoredEntities = new();

    [DataField]
    public TimeSpan StateUpdateAt;

    [DataField]
    public float DamageReturnRatio = 0.75f;

    [DataField]
    public float StaminaDamageReturnRatio = 1f;

    [DataField]
    public SoundSpecifier Sound = new SoundPathSpecifier("/Audio/_Goobstation/Heretic/ark_deathrattle.ogg");

    [DataField]
    public SoundSpecifier ActivationSound = new SoundPathSpecifier("/Audio/_Goobstation/Heretic/piano_hit.ogg");

    [DataField]
    public TimeSpan ActivationTime = TimeSpan.FromSeconds(0.8);

    [DataField]
    public TimeSpan DeactivationTime = TimeSpan.FromSeconds(0.9);

    [DataField]
    public TimeSpan EffectTime = TimeSpan.FromSeconds(5);

    [DataField]
    public Dictionary<SacramentsState, string> SpriteStates = new()
    {
        { SacramentsState.Opening, "eye_open" },
        { SacramentsState.Open, "eye_pulse" },
        { SacramentsState.Closing, "eye_close" },
    };

    public override Enum Key { get; set; } = SacramentsKey.Key;

    [DataField]
    public override SpriteSpecifier? Sprite { get; set; } =
        new SpriteSpecifier.Rsi(new ResPath("_Goobstation/Heretic/Effects/effects.rsi"), "eye_open");
}
