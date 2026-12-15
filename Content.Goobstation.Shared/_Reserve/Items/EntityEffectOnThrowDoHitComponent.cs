// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityConditions;
using Content.Shared.EntityEffects;

using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Goobstation.Shared._Reserve.Items;

/// <summary>
/// Applies entity effects when thrown item hits them
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class EntityEffectOnThrowDoHitComponent : Component
{
    /// <summary>
    /// Conditions for target
    /// </summary>
    [DataField]
    public EntityCondition[]? TargetConditions;

    /// <summary>
    /// The effects to apply on target when hit
    /// </summary>
    [DataField]
    public EntityEffect[]? TargetEffects;

    /// <summary>
    /// The effects to apply on thrown item when hit
    /// </summary>
    [DataField]
    public EntityEffect[]? Effects;
}
