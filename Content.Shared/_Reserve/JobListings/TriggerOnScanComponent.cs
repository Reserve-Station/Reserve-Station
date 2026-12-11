// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Shared._Reserve.JobListings;

/// <summary>
/// Triggers an output key when the attached scanalyzer finishes scanning.
/// </summary>
[RegisterComponent]
public sealed partial class TriggerOnScanComponent : Component
{
    [DataField]
    public string KeyOut = "trigger";
}
