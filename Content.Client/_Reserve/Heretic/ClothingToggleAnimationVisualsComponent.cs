using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components;

namespace Content.Client._Reserve.Heretic;

[RegisterComponent]
public sealed partial class ClothingToggleAnimationVisualsComponent : Component
{
    [DataField]
    public ToggleAnimationState State = ToggleAnimationState.All;
}
