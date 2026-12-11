// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared.Whitelist;

namespace Content.Shared._Reserve.Antags.BloodCult.Repulse;

[RegisterComponent]
public sealed partial class BloodCultRepulseComponent : Component
{
    [DataField]
    public float ForceMultiplier = 13000;

    [DataField]
    public TimeSpan KnockdownDuration = TimeSpan.FromSeconds(3);

    [DataField]
    public TimeSpan StunDuration = TimeSpan.FromSeconds(3);

    [DataField]
    public EntityWhitelist? TargetBlacklist;
}
