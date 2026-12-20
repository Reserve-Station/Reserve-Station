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
    [DataField] public TimeSpan PhaseDuration = TimeSpan.FromSeconds(8);
    [DataField] public TimeSpan PhaseCooldown = TimeSpan.FromSeconds(15);
    public TimeSpan? PhaseEndsAt;
    public EntityUid? Action;
    public bool Active;
    public bool AddedStealth;
    public float OriginalVisibility;
    public float OriginalDistance;
    public Dictionary<string, (int Mask, int Layer)> OriginalFixtures = new();
}

[RegisterComponent]
public sealed partial class HoloparasiteSelectionComponent : Component
{
    public EntityUid User;
    public EntityUid Target;
}
