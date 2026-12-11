// Based on wwdpublic (White Dream) Blood Cult
using Robust.Shared.Audio;

namespace Content.Server._Reserve.Antags.BloodCult.Runes.Teleport;

[RegisterComponent]
public sealed partial class CultRuneTeleportComponent : Component
{
    [DataField]
    public float TeleportGatherRange = 0.65f;

    [DataField]
    public string Name = "";

    [DataField]
    public SoundPathSpecifier TeleportInSound = new("/Audio/_Reserve/Effects/BloodCult/veilin.ogg");

    [DataField]
    public SoundPathSpecifier TeleportOutSound = new("/Audio/_Reserve/Effects/BloodCult/veilout.ogg");
}
