// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.CultItem;
using Content.Shared.Ensnaring.Components;
using Robust.Shared.Physics.Events;

namespace Content.Shared._Reserve.Antags.BloodCult.Items.Bola;

public sealed class BloodCultBolaSystem : EntitySystem
{
    public override void Initialize()
    {
        SubscribeLocalEvent<EnsnaringComponent, PreventCollideEvent>(OnPreventCollide);
    }

    private void OnPreventCollide(Entity<EnsnaringComponent> ent, ref PreventCollideEvent args)
    {
        if (HasComp<CultItemComponent>(ent) && HasComp<BloodCultistComponent>(args.OtherEntity))
            args.Cancelled = true;
    }
}
