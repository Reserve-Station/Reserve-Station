// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Server._Reserve.Animals;

/// <summary>
/// Raised on an egg layer before it lays an egg, by the action or on its own. Cancel to stop it.
/// Raised before any hunger is spent.
/// </summary>
[ByRefEvent]
public record struct EggLayAttemptEvent(bool Cancelled = false);
