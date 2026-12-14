using Robust.Shared.Prototypes;

namespace Content.Server.Guardian;

public enum HoloparasiteKind : byte
{
    Classic,
    Assassin,
    Charger,
    Lightning
}

[RegisterComponent]
public sealed partial class HoloparasitePowerComponent : Component
{
    [DataField] public HoloparasiteKind Kind;
    public EntityUid? Action;
    public bool Active;
    public bool AddedStealth;
    public float OriginalDistance;
    public Dictionary<string, (int Mask, int Layer)> OriginalFixtures = new();
}

[RegisterComponent]
public sealed partial class HoloparasiteSelectionComponent : Component
{
    public EntityUid User;
    public EntityUid Target;
}
