namespace Content.Server._Reserve.Exterminator;

[RegisterComponent]
public sealed partial class ExterminatorFleshComponent : Component;

[RegisterComponent]
public sealed partial class ExterminatorEndoskeletonComponent : Component;

[RegisterComponent]
public sealed partial class ExterminatorRuleComponent : Component
{
    /// <summary>Optional mind chosen by an administrator instead of a random crewmember.</summary>
    [DataField]
    public EntityUid? TargetMind;

    [DataField]
    public EntityUid? Spawner;
}
