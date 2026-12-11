using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.EntityEffects;

namespace Content.Shared._Reserve.EntityEffects;

public sealed partial class OpenDoor : EntityEffectBase<OpenDoor>
{
    [DataField]
    public bool Value;
}

public sealed partial class OpenDoorEffectSystem : EntityEffectSystem<DoorComponent, OpenDoor>
{
    [Dependency] private SharedDoorSystem _door = default!;

    protected override void Effect(Entity<DoorComponent> ent, ref EntityEffectEvent<OpenDoor> args)
    {
        _door.StartOpening(ent, ent.Comp, args.User, true);
    }
}
