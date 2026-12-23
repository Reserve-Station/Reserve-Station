// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityEffects;
using Content.Shared.FixedPoint;

namespace Content.Shared._Reserve.Antags.Vampires.EntityEffects;

/// <summary>
///     Counts metabolized holy water towards freeing a vampire thrall.
/// </summary>
public sealed partial class ThrallHolyWater : EntityEffectBase<ThrallHolyWater>
{
    /// <summary>
    ///     Units of reagent per point of metabolism scale. Must match the reagent's metabolism rate.
    /// </summary>
    [DataField]
    public FixedPoint2 Units = FixedPoint2.New(0.5f);
}
