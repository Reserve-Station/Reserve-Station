using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.Medical;

[RegisterComponent, NetworkedComponent]
public sealed partial class SurgeryBatteryStepComponent : Component
{
    [DataField]
    public bool Insert;
}