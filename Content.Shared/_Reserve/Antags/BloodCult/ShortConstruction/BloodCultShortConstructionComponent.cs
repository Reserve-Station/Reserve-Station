// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared._White.RadialSelector;
using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.Antags.BloodCult.ShortConstruction;

/// <summary>
/// Allows crafting or starting placement of configured construction prototypes from a radial selector UI.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class BloodCultShortConstructionComponent : Component
{
    [DataField(required: true)]
    public List<RadialSelectorEntry> Entries = new();
}
