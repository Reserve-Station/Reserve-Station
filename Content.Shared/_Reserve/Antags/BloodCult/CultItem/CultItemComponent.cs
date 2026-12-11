// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared.Whitelist;

namespace Content.Shared._Reserve.Antags.BloodCult.CultItem;

[RegisterComponent]
public sealed partial class CultItemComponent : Component
{
    [DataField]
    public EntityWhitelist? Whitelist = new() { Components = ["BloodCultist", "Ghost"] };

    [DataField]
    public TimeSpan KnockdownDuration = TimeSpan.FromSeconds(2);
}
