using Content.Shared.EntityEffects;
using Content.Shared.Silicons.StationAi;

namespace Content.Shared._Reserve.EntityEffects;

public sealed partial class KillAi : EntityEffectBase<KillAi>;

public sealed class KillAiEffectSystem : EntityEffectSystem<StationAiHolderComponent, KillAi>
{
    protected override void Effect(Entity<StationAiHolderComponent> entity, ref EntityEffectEvent<KillAi> args)
    {
        QueueDel(entity.Comp.Slot.ContainerSlot?.ContainedEntity);
    }
}
