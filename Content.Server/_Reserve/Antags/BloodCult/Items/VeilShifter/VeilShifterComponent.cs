// Based on wwdpublic (White Dream) Blood Cult
using Robust.Shared.Audio;

namespace Content.Server._Reserve.Antags.BloodCult.Items.VeilShifter;

[RegisterComponent]
public sealed partial class VeilShifterComponent : Component
{
    [DataField]
    public int Charges = 4;

    [DataField]
    public int TeleportDistanceMax = 10;

    [DataField]
    public int TeleportDistanceMin = 5;

    // How many times it will try to find safe location before aborting the operation?
    [DataField]
    public int Attempts = 10;

    [DataField]
    public SoundPathSpecifier TeleportInSound = new("/Audio/_Reserve/Effects/BloodCult/veilin.ogg");

    [DataField]
    public SoundPathSpecifier TeleportOutSound = new("/Audio/_Reserve/Effects/BloodCult/veilout.ogg");

    [DataField]
    public string? TeleportInEffect = "BloodCultTeleportInEffect";

    [DataField]
    public string? TeleportOutEffect = "BloodCultTeleportOutEffect";
}
