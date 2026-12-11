// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared._Reserve.Antags.BloodCult.PhaseShift;
using Content.Shared.Eye;
using Robust.Server.GameObjects;

namespace Content.Server._Reserve.Antags.BloodCult.Constructs.PhaseShift;

public sealed class BloodCultPhaseShiftSystem : SharedBloodCultPhaseShiftSystem
{
    [Dependency] private readonly VisibilitySystem _visibilitySystem = default!;

    protected override void OnComponentStartup(Entity<BloodCultPhaseShiftedComponent> ent, ref ComponentStartup args)
    {
        base.OnComponentStartup(ent, ref args);

        if (!TryComp<VisibilityComponent>(ent, out var visibility))
            return;

        _visibilitySystem.AddLayer((ent, visibility), (int) VisibilityFlags.Ghost, false);
        _visibilitySystem.RemoveLayer((ent, visibility), (int) VisibilityFlags.Normal, false);
        _visibilitySystem.RefreshVisibility(ent);
    }

    protected override void OnComponentShutdown(Entity<BloodCultPhaseShiftedComponent> ent, ref ComponentShutdown args)
    {
        base.OnComponentShutdown(ent, ref args);

        if (!TryComp<VisibilityComponent>(ent, out var visibility))
            return;

        _visibilitySystem.RemoveLayer((ent, visibility), (int) VisibilityFlags.Ghost, false);
        _visibilitySystem.AddLayer((ent, visibility), (int) VisibilityFlags.Normal, false);
        _visibilitySystem.RefreshVisibility(ent);
    }
}
