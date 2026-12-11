using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.EntityEffects;

namespace Content.Shared._Reserve.EntityEffects;

public sealed partial class ToggleDoorState : EntityEffectBase<ToggleDoorState>;

public sealed partial class ToggleDoorStateEffectSystem : EntityEffectSystem<DoorComponent, ToggleDoorState>
{
    [Dependency] private SharedDoorSystem _door = default!;

    protected override void Effect(Entity<DoorComponent> ent, ref EntityEffectEvent<ToggleDoorState> args)
    {
        _door.TryToggleDoor(ent, ent.Comp, args.User, predicted: true);
    }
}
