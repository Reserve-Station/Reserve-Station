using Content.Shared.EntityEffects;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared._Reserve.Heretic.Rituals.EntityEffects;

[Serializable, NetSerializable, ImplicitDataDefinitionForInheritors]
public abstract partial class EntityEffectNetworkEvent : EntityEventArgs
{
    [DataField]
    public NetEntity? Entity;
}

public sealed partial class RaiseNetworkEventsEffectSystem : EntityEffectSystem<MetaDataComponent, RaiseNetworkEvents>
{
    [Dependency] private INetManager _net = default!;

    protected override void Effect(Entity<MetaDataComponent> entity, ref EntityEffectEvent<RaiseNetworkEvents> args)
    {
        if (_net.IsClient)
            return;

        var netEnt = GetNetEntity(entity, entity.Comp);

        foreach (var ev in args.Effect.Events)
        {
            ev.Entity = netEnt;
            RaiseNetworkEvent(ev);
        }
    }
}
public sealed partial class RaiseNetworkEvents : EntityEffectBase<RaiseNetworkEvents>
{
    [DataField(required: true), NonSerialized]
    public EntityEffectNetworkEvent[] Events = default!;
}
