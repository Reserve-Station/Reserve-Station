using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.EntityEffects;

namespace Content.Shared._Reserve.EntityEffects;

public sealed partial class ToggleDoorBolts : EntityEffectBase<ToggleDoorBolts>;

public sealed partial class ToggleDoorBoltsEffectSystem : EntityEffectSystem<DoorBoltComponent, ToggleDoorBolts>
{
    [Dependency] private SharedDoorSystem _door = default!;

    protected override void Effect(Entity<DoorBoltComponent> ent, ref EntityEffectEvent<ToggleDoorBolts> args)
    {
        _door.SetBoltsDown(ent, !ent.Comp.BoltsDown, args.User, predicted: true);
    }
}
