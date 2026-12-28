// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Actions;
using Content.Shared.DoAfter;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Reserve.Mobs;

[RegisterComponent]
public sealed partial class IpcSelfRestartComponent : Component
{
    [DataField]
    public EntProtoId Action = "ActionIpcSelfRestart";

    /// <summary>
    /// Fraction of maximum battery charge consumed by a successful restart.
    /// </summary>
    [DataField]
    public float ChargeFraction = 0.2f;

    [DataField]
    public TimeSpan RestartDelay = TimeSpan.FromSeconds(8);

    [DataField]
    public TimeSpan RecoveryStun = TimeSpan.FromSeconds(3);

    [DataField]
    public TimeSpan SpeechRecovery = TimeSpan.FromSeconds(5);

    [DataField]
    public float RecoverySpeedModifier = 0.85f;

    [DataField]
    public float RecoveryStaminaFraction = 0.05f;

    public TimeSpan? NextRecoveryDrain;
    public TimeSpan RecoveryEnds;

    [DataField]
    public TimeSpan RestartCooldown = TimeSpan.FromMinutes(8);

    public TimeSpan CooldownUntil;
    public EntityUid? ActionEntity;
    public DoAfterId? PendingRestart;
    public EntityUid? StartingMind;
    public TimeSpan SpeechFaultUntil;
}

public sealed partial class IpcSelfRestartEvent : InstantActionEvent;

[Serializable, NetSerializable]
public sealed partial class IpcSelfRestartDoAfterEvent : SimpleDoAfterEvent;
