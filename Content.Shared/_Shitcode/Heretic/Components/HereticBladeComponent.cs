// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.EntityEffects;
using Content.Shared.Heretic;
using Content.Shared.Heretic.Prototypes;

namespace Content.Shared.Heretic.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class HereticBladeComponent : Component
{
    [DataField]
    // Reserve start: Trauma heretic
    public HereticPath? Path;

    [DataField]
    public EntityEffect[]? ThrowEffects;

    [DataField]
    public EntityEffect[]? Effects;

    [DataField, NonSerialized]
    public HereticBladeBonusEvent? BonusEvent;

    /// <summary>
    /// Path stage -> effect probability
    /// </summary>
    [DataField]
    public Dictionary<int, float> Probabilities = new()
    {
        { 0, 1f },
    };
    // Reserve end

    [DataField]
    public SoundSpecifier? ShatterSound = new SoundCollectionSpecifier("GlassBreak");

    [DataField]
    public SoundSpecifier ArrivalSound = new SoundPathSpecifier("/Audio/Effects/teleport_arrival.ogg");

    [DataField]
    public SoundSpecifier DepartureSound = new SoundPathSpecifier("/Audio/Effects/teleport_departure.ogg");
}
