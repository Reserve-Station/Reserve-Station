using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.Medical;

/// <summary>
/// Prevents wounds and trauma from spilling a plasmaman's circulating plasma.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class PlasmamanBloodlessComponent : Component;
