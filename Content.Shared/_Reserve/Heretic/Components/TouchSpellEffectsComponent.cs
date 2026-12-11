using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.EntityConditions;
using Content.Shared.EntityEffects;

namespace Content.Shared._Reserve.Heretic.Components;

/// <summary>
/// Applies entity effects to the target on touch spell use, if conditions pass
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class TouchSpellEffectsComponent : Component
{
    [DataField]
    public EntityEffect[]? Effects;

    [DataField]
    public EntityCondition[]? Conditions;
}
