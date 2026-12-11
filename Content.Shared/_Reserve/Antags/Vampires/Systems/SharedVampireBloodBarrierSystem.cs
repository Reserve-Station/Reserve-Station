using Content.Goobstation.Common.Religion;
using Content.Shared._Reserve.Antags.Vampires.Components;
using Robust.Shared.Physics.Events;

namespace Content.Shared._Reserve.Antags.Vampires.Systems;

public sealed class SharedVampireBloodBarrierSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<VampireBloodBarrierComponent, PreventCollideEvent>(OnPreventCollide);
    }

    private void OnPreventCollide(Entity<VampireBloodBarrierComponent> ent, ref PreventCollideEvent args)
    {
        if (HasComp<VampireComponent>(args.OtherEntity) || HasComp<BibleUserComponent>(args.OtherEntity))
            args.Cancelled = true;
    }
}
