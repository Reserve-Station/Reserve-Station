// SPDX-FileCopyrightText: 2025 LuciferEOS <stepanteliatnik2022@gmail.com>
// SPDX-FileCopyrightText: 2025 ReserveBot <211949879+ReserveBot@users.noreply.github.com>
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Actions;
using Robust.Shared.Prototypes;

namespace Content.Goobstation.Shared._Slon.Spider;

/// <summary>
/// Gives the entity an action that weaves a dense web passage on its tile after a do-after.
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
    /// The action granted on map init.
    /// </summary>
    [DataField]
    public EntProtoId WebAction = "ActionWebPassage";

    [DataField]
    public EntityUid? Action;

    /// <summary>
    /// How long weaving the web takes, in seconds.
    /// </summary>
    [DataField]
    public float DoAfter = 10f;
}

public sealed partial class WebPassageActionEvent : InstantActionEvent;
