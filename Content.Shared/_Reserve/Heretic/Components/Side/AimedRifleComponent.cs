using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Whitelist;

namespace Content.Shared._Reserve.Heretic.Components.Side;

/// <summary>
/// Adds "aiming" functionality with do-after for a gun when right-clicking target in combat mode
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class AimedRifleComponent : Component
{
    /// <summary>
    /// How long does aiming take per tile between us and target
    /// </summary>
    [DataField]
    public TimeSpan AimTimePerDistance = TimeSpan.FromMilliseconds(200);

    /// <summary>
    /// Max aim du-after time
    /// </summary>
    [DataField]
    public TimeSpan MaxAimTime = TimeSpan.FromSeconds(10);

    /// <summary>
    /// If distance is less than this, we can't aim
    /// </summary>
    [DataField]
    public float MinDistance = 4f;

    /// <summary>
    /// If distance is greater than this, we can't aim
    /// </summary>
    [DataField]
    public float MaxDistance = 30f;

    /// <summary>
    /// Target we are currently aiming at
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid? AimingAt;

    /// <summary>
    /// Determines whether we can aim at target
    /// </summary>
    [DataField]
    public EntityWhitelist? AimWhitelist;

    /// <summary>
    /// Use delay id that prevents aiming immediately after aiming shot
    /// </summary>
    [DataField]
    public string AimUseDelayId = "aim";

    /// <summary>
    /// Whether Target will be visually marked with <see cref="AimedRifleMarkerComponent"/> when aiming at it
    /// </summary>
    [DataField]
    public bool ShowMark = true;

    [ViewVariables]
    public bool EmpowerNextShot;
}
