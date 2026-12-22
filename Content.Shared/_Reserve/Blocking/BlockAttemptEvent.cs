// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Shared._Reserve.Blocking;

/// <summary>
/// Raised on a shield before it absorbs damage on behalf of its user.
/// </summary>
[ByRefEvent]
public record struct BlockAttemptEvent(EntityUid User, bool Cancelled = false);
