// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Actions;
using Robust.Shared.Prototypes;

namespace Content.Goobstation.Shared._Reserve.Spider;

/// <summary>
/// Lets the entity weave a dense web passage on its tile after a do-after.
/// The action itself is granted with <see cref="ActionGrantComponent"/>.
/// </summary>
[RegisterComponent]
public sealed partial class WebPassageActionComponent : Component
{
    /// <summary>
    /// The web entity spawned when the do-after finishes.
    /// </summary>
    [DataField]
    public EntProtoId SpawnId = "SpiderWebPassage";

    /// <summary>
    /// How long weaving the web takes.
    /// </summary>
    [DataField]
    public TimeSpan DoAfter = TimeSpan.FromSeconds(10);
}

public sealed partial class WebPassageActionEvent : InstantActionEvent;
