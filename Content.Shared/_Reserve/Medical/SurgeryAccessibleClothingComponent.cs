using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.Medical;

/// <summary>
/// Clothing that permits surgery without being removed.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class SurgeryAccessibleClothingComponent : Component;
