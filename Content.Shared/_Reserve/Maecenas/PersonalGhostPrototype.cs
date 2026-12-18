// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Goobstation.Common.Patrons;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Reserve.Maecenas;

/// <summary>
/// A ghost sprite the listed ckeys or Maecenas tiers can choose, for both ghosts and admin ghosts.
/// </summary>
[Prototype]
public sealed partial class PersonalGhostPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    /// <summary>
    /// Ckeys this ghost is personal to. A personal ghost is applied by default until they pick another one.
    /// </summary>
    [DataField]
    public List<string> Ckey = new();

    /// <summary>
    /// Maecenas tiers that unlock this ghost. Never applied by default, the player has to pick it.
    /// </summary>
    [DataField]
    public List<ProtoId<PatronTierPrototype>> Tiers = new();

    [DataField(required: true)]
    public SpriteSpecifier.Rsi Sprite = default!;

    /// <summary>
    /// Scale of the ghost's base layer, for sprites bigger than the standard ghost.
    /// </summary>
    [DataField]
    public Vector2 Scale = Vector2.One;
}
