using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.EntityEffects;

namespace Content.Shared._Reserve.EntityEffects;

public sealed partial class SetBoltsDown : EntityEffectBase<SetBoltsDown>
{
    [DataField]
    public bool Value;
}

public sealed partial class SetBoltsDownEffectSystem : EntityEffectSystem<DoorBoltComponent, SetBoltsDown>
{
    [Dependency] private SharedDoorSystem _door = default!;

    protected override void Effect(Entity<DoorBoltComponent> ent, ref EntityEffectEvent<SetBoltsDown> args)
    {
        _door.SetBoltsDown(ent, args.Effect.Value, args.User, true);
    }
}
