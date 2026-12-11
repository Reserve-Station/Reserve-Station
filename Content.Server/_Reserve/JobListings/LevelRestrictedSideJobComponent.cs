// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Server._Reserve.JobListings;

/// <summary>
/// Cancels generating a sidejob if the traitor doesn't have the specific 'effective reputation level'.
/// </summary>
[RegisterComponent]
public sealed partial class LevelRestrictedSideJobComponent : Component
{
    /// <summary>
    /// The minimum effective reputation level the traitor must have.
    /// </summary>
    [DataField]
    public int Level;
}
