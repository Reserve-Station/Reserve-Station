// SPDX-License-Identifier: AGPL-3.0-or-later
using Content.Goobstation.Shared.Xenobiology.Components;
using Content.Shared.EntityEffects;
using Content.Shared.EntityEffects.Effects;
using Robust.Shared.Prototypes;

namespace Content.Goobstation.Shared.EntityEffects;

public sealed partial class ModifySlimeComponentSystem : EntityEffectSystem<SlimeComponent, ModifySlimeComponent>
{
    protected override void Effect(Entity<SlimeComponent> entity, ref EntityEffectEvent<ModifySlimeComponent> args)
    {
        var slime = entity.Comp;
        var effect = args.Effect;

        // Reserve edit start: Trauma Xenobio
        if (effect.ExtractBonus is { } extracts)
            slime.ExtractsProduced = Math.Min(slime.ExtractsProduced + extracts, effect.ExtractLimit);
        if (effect.OffspringBonus is { } offspring)
            slime.MaxOffspring = Math.Min(slime.MaxOffspring + offspring, effect.OffspringLimit);
        // Reserve edit end: Trauma Xenobio

        if (effect.ChanceModifier is { } chanceMod)
            slime.MutationChance = Math.Clamp(slime.MutationChance + chanceMod, 0f, 1f);

        Dirty(entity);
    }
}

public sealed partial class ModifySlimeComponent : EntityEffectBase<ModifySlimeComponent>
{
    /// <summary>
    /// How many additional extracts will be produced?
    /// </summary>
    [DataField]
    public int? ExtractBonus;

    /// <summary>
    /// How many additional offspring MAY be produced?
    /// </summary>
    [DataField]
    public int? OffspringBonus;

    // Reserve edit start: Trauma Xenobio
    [DataField]
    public int ExtractLimit = 8;

    [DataField]
    public int OffspringLimit = 6;
    // Reserve edit end: Trauma Xenobio

    /// <summary>
    /// How much will we increase/decrease the mutation chance?
    /// </summary>
    [DataField]
    public float? ChanceModifier;

    public override string? EntityEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => null; // todo add something here
}
