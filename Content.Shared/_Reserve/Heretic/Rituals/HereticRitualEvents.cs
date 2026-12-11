using Content.Shared.EntityConditions;
using Content.Shared.EntityEffects;

namespace Content.Shared._Reserve.Heretic.Rituals;

[ByRefEvent]
public readonly record struct HereticRitualEffectEvent<T>(T Effect, Entity<HereticRitualRaiserComponent> Ritual, EntityUid? User)
    where T : EntityEffectBase<T>
{
    public readonly T Effect = Effect;

    public readonly Entity<HereticRitualRaiserComponent> Ritual = Ritual;

    public readonly EntityUid? User = User;
}

[ByRefEvent]
public record struct HereticRitualConditionEvent<T>(T Condition, Entity<HereticRitualRaiserComponent> Ritual)
    where T : EntityConditionBase<T>
{
    public bool Result;

    public readonly T Condition = Condition;

    public readonly Entity<HereticRitualRaiserComponent> Ritual = Ritual;
}

[ByRefEvent]
public readonly record struct HereticRitualOwnerSetEvent(EntityUid Owner);
