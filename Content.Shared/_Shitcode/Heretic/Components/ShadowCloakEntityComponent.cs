using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Chat.Prototypes;
using Content.Shared.Speech;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._Shitcode.Heretic.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ShadowCloakEntityComponent : Component
{
    [DataField, AutoNetworkedField]
    public EntityUid? User;

    [DataField]
    public ProtoId<EmoteSoundsPrototype>? EmoteSounds = "ShadowCloak";

    [DataField]
    public ProtoId<SpeechSoundsPrototype>? SpeechSounds = "ShadowCloak";

    [DataField]
    public ProtoId<SpeechVerbPrototype> SpeechVerb = "Hiss";

    [DataField]
    public bool DebuffOnEarlyReveal;

    [DataField]
    public TimeSpan KnockdownTime = TimeSpan.FromSeconds(0.5f);

    [DataField]
    public TimeSpan SlowdownTime = TimeSpan.FromSeconds(10f);

    [DataField]
    public EntProtoId SlowdownEffect = "ShadowCloakRevealStatusEffect";

    [DataField]
    public float DoAfterSlowdown = 3f;

    [DataField]
    public FixedPoint2 DamageBeforeReveal = 25;

    [DataField]
    public float RevealChanceMultiplier = 0.01f; // Reserve: Trauma heretic

    [DataField, AutoNetworkedField] // Reserve: Trauma heretic
    public FixedPoint2 SustainedDamage = 0f;

    [DataField]
    public TimeSpan RevealCooldown = TimeSpan.FromMinutes(1f);

    [DataField]
    public TimeSpan ForceRevealCooldown = TimeSpan.FromMinutes(2f);

    [DataField]
    public FixedPoint2 SustainedDamageReductionRate = 1;
    // Reserve start: Trauma heretic

    [DataField]
    public List<string> ShadersToCopy = new()
    {
        "SecondSkin",
        "Aura",
    };
    // Reserve end
}
