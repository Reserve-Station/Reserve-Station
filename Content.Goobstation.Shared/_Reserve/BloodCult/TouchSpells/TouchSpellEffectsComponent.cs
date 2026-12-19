// SPDX-License-Identifier: AGPL-3.0-or-later
using Content.Shared.EntityConditions;
using Content.Shared.EntityEffects;
using Robust.Shared.GameStates;

namespace Content.Goobstation.Shared._Reserve.BloodCult.TouchSpells;

[RegisterComponent, NetworkedComponent]
public sealed partial class TouchSpellEffectsComponent : Component
{
    [DataField] public EntityEffect[]? Effects;
    [DataField] public EntityCondition[]? Conditions;
}
