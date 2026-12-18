using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Goobstation.Common.Patrons;

[Prototype]
public sealed partial class OocIconPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public SpriteSpecifier Icon = default!;

    [DataField]
    public ProtoId<PatronTierPrototype>? Tier; // Reserve edit: Maecenas System - optional for personal icons

    // Reserve edit start: Maecenas System
    /// <summary>
    /// Ckeys that can use this icon as a personal one, regardless of their tiers.
    /// </summary>
    [DataField]
    public List<string> Ckey = new();
    // Reserve edit end: Maecenas System
}
