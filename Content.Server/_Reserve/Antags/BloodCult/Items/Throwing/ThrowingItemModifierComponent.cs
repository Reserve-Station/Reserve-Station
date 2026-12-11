// Based on wwdpublic (White Dream) Blood Cult
namespace Content.Server._Reserve.Antags.BloodCult.Items.Throwing;

[RegisterComponent]
public sealed partial class ThrowingItemModifierComponent : Component
{
    [DataField]
    public float ThrowingMultiplier = 2.0f;
}
