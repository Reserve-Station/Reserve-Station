// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Shared._Reserve.JobListings;

/// <summary>
/// Marker component indicating a steal condition requires scanning with a scanalyzer instead of holding the item.
/// </summary>
[RegisterComponent]
public sealed partial class StealConditionRequireScanComponent : Component;
