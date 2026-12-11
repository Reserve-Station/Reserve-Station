using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared.Examine;

namespace Content.Shared._Reserve.Antags.BloodCult.BloodRites;

public sealed class BloodOrbSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BloodOrbComponent, ExaminedEvent>(OnExamine);
    }

    private void OnExamine(Entity<BloodOrbComponent> ent, ref ExaminedEvent args)
    {
        if (!HasComp<BloodCultistComponent>(args.Examiner))
            return;

        args.PushMarkup(Loc.GetString("blood-orb-stored-blood", ("amount", ent.Comp.StoredBlood.Int())));
        args.PushMarkup(Loc.GetString("blood-orb-examine-hint"));
    }
}
