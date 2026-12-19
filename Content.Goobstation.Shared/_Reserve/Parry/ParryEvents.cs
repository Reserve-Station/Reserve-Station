// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Network;
using Robust.Shared.Serialization;
using System.Numerics;

namespace Content.Goobstation.Shared._Reserve.Parry;

/// <summary>
/// Raised on an item that we used to sucessfully parry/reflect attack
/// </summary>
[ByRefEvent]
public record struct ParriedWithEvent(EntityUid User, EntityUid? Attacker);
