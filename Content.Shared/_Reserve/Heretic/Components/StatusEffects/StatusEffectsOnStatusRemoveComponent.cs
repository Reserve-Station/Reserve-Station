using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Reserve.Heretic.Components.StatusEffects;

[RegisterComponent, NetworkedComponent]
public sealed partial class StatusEffectsOnStatusRemoveComponent : Component
{
    [DataField(required: true)]
    public Dictionary<EntProtoId, TimeSpan> StatusEffects = new();
}
