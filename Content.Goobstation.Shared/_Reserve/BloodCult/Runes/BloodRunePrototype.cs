// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Damage;
using Content.Shared.FixedPoint;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Runes;

/// <summary>
/// A blood cult rune that can be drawn using a cult dagger with <see cref="RuneDrawerComponent"/>.
/// </summary>
[Prototype]
public sealed partial class BloodRunePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// The rune entity to spawn when fully drawn.
    /// </summary>
    [DataField(required: true)]
    public EntProtoId Prototype;

    /// <summary>
    /// The unfinished blood ring to spawn first.
    /// </summary>
    [DataField]
    public EntProtoId Unfinished = "CultRuneUnfinishedRegular";

    /// <summary>
    /// How long it takes to draw the rune.
    /// </summary>
    [DataField]
    public TimeSpan DrawTime = TimeSpan.FromSeconds(4);

    /// <summary>
    /// How many tiles wide the rune is.
    /// Has to be odd, and is used in a squared.
    /// </summary>
    [DataField]
    public int Size = 1;

    /// <summary>
    /// Damage dealt to the user after drawing the rune.
    /// </summary>
    [DataField]
    public DamageSpecifier DrawDamage = new()
    {
        DamageDict = new()
        {
            ["Slash"] = 15,
        }
    };

    /// <summary>
    /// Whether to require placement in and consume one of the randomly picked areas.
    /// </summary>
    [DataField]
    public bool AreaLimited;

    /// <summary>
    /// Whether to require sacrificing the cult's target before placing.
    /// </summary>
    [DataField]
    public bool RequireTarget;

    /// <summary>
    /// If nonzero, the maximum number of this rune a cult can have.
    /// </summary>
    [DataField]
    public int Limit;
}
