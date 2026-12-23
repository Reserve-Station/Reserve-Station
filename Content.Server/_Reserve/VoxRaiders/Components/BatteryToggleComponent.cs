namespace Content.Server._Reserve.VoxRaiders.Components;

[RegisterComponent]
public sealed partial class BatteryToggleComponent : Component
{
    [DataField]
    public float MaxCharge = 60;

    [DataField]
    public float Charge = 60;
}
