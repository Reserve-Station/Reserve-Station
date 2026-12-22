// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.EntityEffects;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Runes.Barrier;

/// <summary>
/// Applies entity effects to this rune when invoked by a cultist.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class CultEffectRuneComponent : Component
{
    [DataField(required: true)]
    public EntityEffect[] Effects = default!;
}
