using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.Exterminator;

[RegisterComponent]
public sealed partial class ExterminatorFleshComponent : Component
{
    public const string CoreContainerId = "exterminator-core";

    [DataField]
    public EntProtoId Endoskeleton = "MobTerminatorEndoskeleton";
}

[RegisterComponent]
public sealed partial class ExterminatorEndoskeletonComponent : Component
{
    [DataField]
    public EntityUid? Skull;
}

[RegisterComponent]
public sealed partial class ExterminatorSkullComponent : Component
{
    [DataField]
    public EntityUid? SavedMind;
}

[RegisterComponent]
public sealed partial class ExterminatorRuleComponent : Component
{
    /// <summary>Optional mind chosen by an administrator instead of a random crewmember.</summary>
    [DataField]
    public EntityUid? TargetMind;

    [DataField]
    public EntityUid? Spawner;
}
