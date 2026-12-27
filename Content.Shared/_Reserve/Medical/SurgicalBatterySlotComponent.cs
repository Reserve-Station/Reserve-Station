using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.Medical;

/// <summary>
/// A locked power cell slot accessed by surgery rather than ordinary item interactions.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class SurgicalBatterySlotComponent : Component;