// Based on wwdpublic (White Dream) Blood Cult
using Robust.Shared.GameStates;
using Robust.Shared.Utility;

namespace Content.Shared._Reserve.Antags.BloodCult.Components;

[NetworkedComponent, RegisterComponent]
public sealed partial class PentagramComponent : Component
{
    public ResPath RsiPath = new("/Textures/_Reserve/BloodCult/Effects/pentagram.rsi");

    public readonly string[] States =
    [
        "halo1",
        "halo2",
        "halo3",
        "halo4",
        "halo5",
        "halo6"
    ];
}
