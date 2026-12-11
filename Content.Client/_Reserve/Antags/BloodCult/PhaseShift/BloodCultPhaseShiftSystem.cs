// Based on wwdpublic (White Dream) Blood Cult
using Content.Client._Reserve.Viewcone;
using Content.Shared._Reserve.Antags.BloodCult.PhaseShift;

namespace Content.Client._Reserve.Antags.BloodCult.PhaseShift;

public sealed class BloodCultPhaseShiftSystem : SharedBloodCultPhaseShiftSystem
{
    private const string PhaseShiftVisibilityKey = "BloodCultPhaseShift";

    [Dependency] private readonly SpriteVisibilitySystem _spriteVis = default!;

    protected override void OnComponentStartup(Entity<BloodCultPhaseShiftedComponent> ent, ref ComponentStartup args)
    {
        base.OnComponentStartup(ent, ref args);

        _spriteVis.UpdateVisibilityModifiers(ent.Owner, PhaseShiftVisibilityKey, 0.35f);
    }

    protected override void OnComponentShutdown(Entity<BloodCultPhaseShiftedComponent> ent, ref ComponentShutdown args)
    {
        base.OnComponentShutdown(ent, ref args);

        if (!TerminatingOrDeleted(ent.Owner))
            _spriteVis.UpdateVisibilityModifiers(ent.Owner, PhaseShiftVisibilityKey, 1f);
    }
}
