namespace Content.Server._Reserve.Heretic.Components;

[RegisterComponent]
public sealed partial class HereticSacrificeTargetComponent : Component
{
    [DataField]
    public HashSet<EntityUid> HereticMinds = new();
}
