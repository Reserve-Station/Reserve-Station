using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared.Damage;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Shitcode.Heretic.Components;

// Reserve start: Trauma heretic
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentPause, AutoGenerateComponentState]
// Reserve end
public sealed partial class FireBlastedComponent : BaseSpriteOverlayComponent
{
    // Reserve start: Trauma heretic
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan NextUpdate;

    [DataField]
    public TimeSpan UpdateDelay = TimeSpan.FromMilliseconds(200);

    // Reserve end
    [DataField]
    public SoundSpecifier? Sound = new SoundPathSpecifier("/Audio/Magic/fireball.ogg");

    [DataField]
    public int BouncesForBonusEffect = 4;

    [DataField]
    /* Reserve: removed
    public float TickInterval = 0.2f;

    [DataField]
    */
    public bool ShouldBounce = true;
    /* Reserve: removed

    [ViewVariables(VVAccess.ReadWrite)]
    public float Accumulator;
    */

    [DataField]
    public int MaxBounces = 4;

    [DataField]
    public TimeSpan BeamTime = TimeSpan.FromSeconds(2);

    [DataField]
    public float Damage = 1f;

    [DataField, AutoNetworkedField]
    public HashSet<EntityUid> HitEntities = new();

    [DataField]
    public float StaminaDamageMultiplier = 2f;

    [DataField]
    public float FireBlastRange = 5f;

    [DataField]
    public float BonusRange = 1f;

    [DataField]
    public EntProtoId BonusEffect = "EffectVolcanoExplosion";

    [DataField]
    public TimeSpan BonusKnockdownTime = TimeSpan.FromSeconds(0.8f);

    [DataField]
    public float FireStacks = 4f;

    [DataField]
    public float BonusFireStacks = 3f;

    [DataField]
    public float CollisionFireStacks = 0.5f;

    [DataField]
    public float FireProtectionPenetration = 0.35f; // Reserve: Trauma heretic

    [DataField]
    public DamageSpecifier FireBlastDamage = new()
    {
        DamageDict =
        {
            { "Heat", 20f },
        },
    };

    [DataField]
    public DamageSpecifier FireBlastBonusDamage = new()
    {
        DamageDict =
        {
            { "Heat", 25f }, // Reserve: Trauma heretic
        },
    };

    [DataField]
    public DamageSpecifier FireBlastBeamCollideDamage = new()
    {
        DamageDict =
        {
            { "Heat", 2.5f },
        },
    };


    [DataField]
    public string FireBlastBeamDataId = "fireblast"; // Reserve: Trauma heretic

    [DataField]
    public SpriteSpecifier FireBlastBeamSprite =
        new SpriteSpecifier.Rsi(new ResPath("/Textures/_Goobstation/Heretic/Effects/effects.rsi"), "solar_beam");

    public override Enum Key { get; set; } = FireBlastedKey.Key;

    [DataField]
    public override SpriteSpecifier? Sprite { get; set; } =
        new SpriteSpecifier.Rsi(new ResPath("_Goobstation/Heretic/Effects/effects.rsi"), "blessed");
}

public enum FireBlastedKey : byte
{
    Key,
}
