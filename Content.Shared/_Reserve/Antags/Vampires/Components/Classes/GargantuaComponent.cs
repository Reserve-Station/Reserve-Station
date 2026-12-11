// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.Antags.Vampires.Components.Classes;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class GargantuaComponent : VampireClassComponent
{
    /// <summary>
    ///     Whether Overwhelming Force toggle is active
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool OverwhelmingForceActive;

    /// <summary>
    ///     Whether vampire is currently charging
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool IsCharging;

    /// <summary>
    ///     Current charge direction as vector
    /// </summary>
    public Vector2 ChargeDirectionVector;

    /// <summary>
    ///     World position where the current charge started
    /// </summary>
    public Vector2 ChargeStartPosition;

    /// <summary>
    ///     Time when the current charge forcibly ends
    /// </summary>
    public TimeSpan ChargeEndTime;

    [DataField]
    public TimeSpan BloodSwellShootPopupCooldown = TimeSpan.FromSeconds(1f);
    [DataField]
    public TimeSpan? BloodSwellShootNextPopupTime;

    [DataField]
    public EntityUid? BloodSwellShootLastGun;

    [DataField]
    public EntityUid? DuelTarget;

    [DataField]
    public TimeSpan? DuelEndTime;

    [DataField]
    public TimeSpan NextDuelHealTick;

    [DataField]
    public List<EntityUid> DuelArenaWalls = new();

    [DataField]
    public SoundSpecifier? DuelEndSound;
}
