namespace Content.Server._Reserve.VoxRaiders.Components;

[RegisterComponent]
public sealed partial class ExtractionMapComponent : Component
{
    public HashSet<EntityUid> Owners = [];
}
