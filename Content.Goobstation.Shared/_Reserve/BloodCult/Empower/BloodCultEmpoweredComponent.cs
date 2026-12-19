// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Alert;
using Content.Shared.Maps;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Empower;

// TODO: change this to be a status effect?
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentPause]
public sealed partial class BloodCultEmpoweredComponent : Component
{
    /// <summary>
    ///     Changes the damage from drawing/using runes.
    /// </summary>
    [DataField]
    public float RuneDamageMultiplier = 0.5f;

    [DataField]
    public float SpellCreationDamageMultiplier = 0.2f;

    [DataField]
    public float SpellCreationTimeMultiplier = 0.4f;

    /// <summary>
    ///     Changes the drawing time of runes.
    /// </summary>
    [DataField]
    public TimeSpan RuneTimeDiscount = TimeSpan.FromSeconds(3);

    /// <summary>
    ///     Increases the amount of spells cultists can create at once.
    /// </summary>
    [DataField]
    public int ExtraSpells = 3;

    /// <summary>
    /// How long empowering lasts.
    /// </summary>
    [DataField]
    public TimeSpan Duration = TimeSpan.FromSeconds(20);

    /// <summary>
    /// When empowering will end.
    /// </summary>
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan EmpowerEnd;

    [DataField]
    public float NearbyCultTileRadius = 1f;

    [DataField]
    public ProtoId<ContentTileDefinition> CultTile = "CultFloor";

    [DataField]
    public ProtoId<AlertPrototype> EmpoweredAlert = "CultEmpowered";
}
