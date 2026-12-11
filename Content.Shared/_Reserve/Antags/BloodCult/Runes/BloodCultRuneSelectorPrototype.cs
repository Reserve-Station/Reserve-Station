// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared.Damage;
using Robust.Shared.Prototypes;

namespace Content.Shared._Reserve.Antags.BloodCult.Runes;

[Prototype]
public sealed partial class BloodCultRunePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public EntProtoId Prototype;

    [DataField]
    public EntProtoId Unfinished = "BloodCultRuneUnfinishedRegular";

    [DataField]
    public int Size = 1;

    [DataField]
    public float DrawTime = 4f;

    [DataField]
    public bool RequireTargetDead;

    [DataField]
    public int RequiredTotalCultists = 1;

    /// <summary>
    /// Damage dealt on rune drawing.
    /// </summary>
    [DataField]
    public DamageSpecifier DrawDamage = new() { DamageDict = new() { ["Slash"] = 15 } };
}
