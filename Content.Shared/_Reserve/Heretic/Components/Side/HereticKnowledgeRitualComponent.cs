using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Heretic.Prototypes;
using Content.Shared._Reserve.Heretic.Prototypes;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Reserve.Heretic.Rituals;

namespace Content.Shared._Reserve.Heretic.Components.Side;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class HereticKnowledgeRitualComponent : Component
{
    [DataField(required: true)]
    public Dictionary<ProtoId<RitualIngredientDatasetPrototype>, int> Datasets;

    [DataField, AutoNetworkedField]
    public List<RitualIngredient> Ingredients = new();
}
