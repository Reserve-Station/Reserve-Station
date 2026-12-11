// Based on wwdpublic (White Dream) Blood Cult
using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.Antags.BloodCult.Runes.Barrier;

[RegisterComponent]
public sealed partial class CultRuneBarrierComponent : Component
{
    [DataField]
    public EntProtoId SpawnPrototype = "BloodCultBarrier";
}
