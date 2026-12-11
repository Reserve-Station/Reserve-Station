using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Content.Shared.StatusIcon;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Shitcode.Heretic.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentPause] // Reserve: Trauma heretic
public sealed partial class StarGazerComponent : Component
{
    [DataField]
    public ProtoId<FactionIconPrototype> MasterIcon = "GhoulHereticMaster"; // Reserve: Trauma heretic

    [DataField]
    public float MaxDistance = 20f;

    [ViewVariables, NonSerialized]
    public ICommonSession? ResettingMindSession;

    [DataField]
    public TimeSpan GhostRoleTime = TimeSpan.FromSeconds(20); // Reserve: Trauma heretic

    // Reserve start: Trauma heretic
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan GhostRoleTimer;
    // Reserve end

    [DataField]
    public TimeSpan ResetDistanceTime = TimeSpan.FromSeconds(5); // Reserve: Trauma heretic

    // Reserve start: Trauma heretic
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan ResetDistanceTimer;
    // Reserve end

    [DataField]
    public EntProtoId TeleportEffect = "EffectCosmicCloud";

    [DataField]
    public SoundSpecifier TeleportSound = new SoundPathSpecifier("/Audio/_Goobstation/Heretic/cosmic_energy.ogg");
    // Reserve start: Trauma heretic

    [DataField]
    public EntProtoId InactiveStatus = "StarGazerInactiveStatusEffect";
    // Reserve end
}
