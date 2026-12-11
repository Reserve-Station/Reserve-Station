using Content.Shared._Reserve.Heretic.Rituals;
using Robust.Shared.Prototypes;

namespace Content.Shared._Reserve.Heretic.Prototypes;

[Prototype]
public sealed partial class RitualIngredientDatasetPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public RitualIngredient[] Ingredients = default!;
}
