// SPDX-FileCopyrightText: 2026 Space Station 14 Contributors
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Heretic;

using Content.Goobstation.Common.Heretic;
using Content.Shared._Reserve.Heretic.Events;
using Content.Shared._Reserve.Heretic.Rituals;
using Content.Shared.EntityEffects;
using Robust.Shared.Prototypes;

namespace Content.Shared.Heretic.Prototypes;

[Prototype]
public sealed partial class HereticKnowledgePrototype : IPrototype
{
    [IdDataField] public string ID { get; private set; } = default!;

    [DataField] public HereticPath? Path; // Reserve: string? -> HereticPath?

    [DataField] public int Stage = 1;

    /// <summary>
    ///     Indicates that this should not be on a main branch.
    /// </summary>
    [DataField] public bool SideKnowledge = false;

    /// <summary>
    ///     What event should be raised
    /// </summary>
    [DataField, NonSerialized] public HereticKnowledgeEvent? Event;

    // Reserve start: entity effects and mind event on knowledge
    [DataField] public EntityEffect[]? Effects;

    /// <summary>
    ///     What event should be raised (on mind)
    /// </summary>
    [DataField] public object? MindEvent;
    // Reserve end

    /// <summary>
    ///     What rituals should be given
    /// </summary>
    [DataField] public List<EntProtoId<HereticRitualComponent>>? RitualPrototypes; // Reserve: entity-based rituals

    /// <summary>
    ///     What actions should be given
    /// </summary>
    [DataField] public List<EntProtoId>? ActionPrototypes;

    /// <summary>
    ///     Used for codex
    /// </summary>
    [DataField] public string LocName = string.Empty;

    /// <summary>
    ///     Used for codex
    /// </summary>
    [DataField] public string LocDesc = string.Empty;
}
