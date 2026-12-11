// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared.Damage;
using Content.Shared.Whitelist;
using Robust.Shared.Audio;

namespace Content.Server._Reserve.Antags.BloodCult.Items.Whetstone;

[RegisterComponent]
public sealed partial class BloodCultWhetstoneComponent : Component
{
    [DataField]
    public int Uses = 1;

    [DataField]
    public DamageSpecifier DamageIncrease = new()
    {
        DamageDict = new()
        {
            ["Slash"] = 4
        }
    };

    [DataField]
    public float MaximumIncrease = 25f;

    [DataField]
    public EntityWhitelist? Whitelist;

    [DataField]
    public EntityWhitelist? Blacklist;

    [DataField]
    public SoundSpecifier SharpenAudio = new SoundPathSpecifier("/Audio/Items/sheath.ogg");
}
