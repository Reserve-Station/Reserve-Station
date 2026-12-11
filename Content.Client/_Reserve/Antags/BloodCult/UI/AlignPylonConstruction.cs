// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared._Reserve.Antags.BloodCult.Components;
using Robust.Client.Placement;
using Robust.Client.Placement.Modes;
using Robust.Shared.Map;

namespace Content.Client._Reserve.Antags.BloodCult.UI;

public sealed class AlignPylonConstruction : SnapgridCenter
{
    [Dependency] private readonly IEntityManager _entityManager = default!;

    private readonly EntityLookupSystem _lookup;
    private readonly HashSet<Entity<PylonComponent>> _pylons = new();

    private const float PylonLookupRange = 10;

    public AlignPylonConstruction(PlacementManager pMan) : base(pMan)
    {
        IoCManager.InjectDependencies(this);
        _lookup = _entityManager.System<EntityLookupSystem>();
    }

    public override bool IsValidPosition(EntityCoordinates position)
    {
        return base.IsValidPosition(position) && !CheckForOtherPylons(position, PylonLookupRange);
    }

    private bool CheckForOtherPylons(EntityCoordinates coordinates, float range)
    {
        _pylons.Clear();
        _lookup.GetEntitiesInRange(coordinates, range, _pylons);
        return _pylons.Count > 0;
    }
}
