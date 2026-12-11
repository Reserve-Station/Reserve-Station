using Robust.Shared.Network;
using Content.Shared.Coordinates;
using Content.Shared.Throwing;

namespace Content.Shared._Reserve.BloodSplatter;

public sealed class BloodSplatterOnLandSystem : EntitySystem
{
    [Dependency] private readonly INetManager _net = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<BloodSplatterOnLandComponent, LandEvent>(OnLand);
    }

    private void OnLand(Entity<BloodSplatterOnLandComponent> ent, ref LandEvent args)
    {
        if (_net.IsClient)
            return;

        Spawn(ent.Comp.Decal, ent.Owner.ToCoordinates());

        if (ent.Comp.DeleteEntity)
            QueueDel(ent);
    }
}
