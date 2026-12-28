// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.Mobs;

/// <summary>
/// Controls movement and heat consequences of a missing IPC coolant pump.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class IpcCoolingComponent : Component
{
    [DataField]
    public float SlowdownTime = 60f;

    [DataField]
    public float InitialSlowdown = 0.01f;

    [DataField]
    public float MaximumSlowdown = 0.10f;

    [DataField]
    public float InitialHeatingRate = 0.15f;

    [DataField]
    public float HeatingRateIncrease = 0.01f;

    [DataField]
    public float MaximumHeatingRate = 12f;

    [DataField]
    public float RecoveryCoolingRate = 2f;

    [DataField]
    public float OperatingTemperature = 310.15f;

    [AutoNetworkedField]
    public float SpeedMultiplier = 1f;

    public float MissingSeconds;
    public bool Recovering;
}
