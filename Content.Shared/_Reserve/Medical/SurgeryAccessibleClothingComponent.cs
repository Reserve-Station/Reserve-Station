using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.Medical;

/// <summary>
/// Одежда, через которую можно проводить хирургические операции.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class SurgeryAccessibleClothingComponent : Component;
