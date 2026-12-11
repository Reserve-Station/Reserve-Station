// Based on wwdpublic (White Dream) Blood Cult
namespace Content.Server._Reserve.GameTicking.Rules.Components;

[RegisterComponent]
public sealed partial class RendingRunePlacementMarkerComponent : Component
{
    [DataField]
    public bool IsActive;

    [DataField]
    public float DrawingRange = 10;
}
