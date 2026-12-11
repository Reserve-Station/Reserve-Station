using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Robust.Shared.Physics.Events;

namespace Content.Shared._Reserve.Antags.BloodCult.CultBarrier;

public sealed class SharedBloodCultBarrierSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BloodCultBarrierComponent, PreventCollideEvent>(OnPreventCollide);
    }

    private void OnPreventCollide(Entity<BloodCultBarrierComponent> ent, ref PreventCollideEvent args)
    {
        if (HasComp<BloodCultistComponent>(args.OtherEntity))
            args.Cancelled = true;
    }
}
