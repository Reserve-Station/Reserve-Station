using System.Numerics;
using Content.Shared.Pinpointer;
using Robust.Shared.Map.Components;
using Content.Shared.Station;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;

/// <summary>
/// Ritual areas use the station beacons' round-start positions.
/// </summary>
public sealed partial class BloodCultAreaSystem : EntitySystem
{
    [Dependency] private SharedStationSystem _station = default!;
    [Dependency] private IRobustRandom _random = default!;

    [Dependency] private SharedMapSystem _map = default!;

    private const float RitualRadius = 5f;
    public static readonly EntProtoId FallbackArea = "BloodCultFallbackRitualArea";

    public void SelectAreas(Entity<BloodCultRuleComponent> rule)
    {
        var candidates = new Dictionary<EntProtoId, NetCoordinates>();
        var query = AllEntityQuery<NavMapBeaconComponent, TransformComponent, MetaDataComponent>();
        while (query.MoveNext(out var uid, out _, out var xform, out var meta))
        {
            if (!xform.Anchored || xform.GridUid != xform.ParentUid ||
                meta.EntityPrototype is not { } proto || _station.GetOwningStation(uid, xform) != rule.Comp.Station)
                continue;

            EntProtoId id = proto.ID;
            if (rule.Comp.AreaPool.Contains(id))
                candidates.TryAdd(id, GetNetCoordinates(xform.Coordinates));
        }

        rule.Comp.RitualAreas.Clear();
        rule.Comp.RitualAreaPositions.Clear();
        var pool = new List<EntProtoId>(candidates.Keys);
        while (pool.Count > 0 && rule.Comp.RitualAreas.Count < rule.Comp.AreaCount)
        {
            var id = _random.Pick(pool);
            pool.Remove(id);
            rule.Comp.RitualAreas.Add(id);
            rule.Comp.RitualAreaPositions.Add(id, candidates[id]);
        }

        // Maps without the preferred department beacons still need one chance to summon.
        // The fallback is a one-use station-wide permission, not an actual map beacon.
        if (rule.Comp.RitualAreas.Count == 0)
            rule.Comp.RitualAreas.Add(FallbackArea);

        Dirty(rule);
    }

    public EntProtoId? GetArea(EntityUid target, Entity<BloodCultRuleComponent> rule)
        => GetArea(Transform(target).Coordinates, rule);

    public EntProtoId? GetArea(EntityCoordinates coords, Entity<BloodCultRuleComponent> rule)
    {
        var net = GetNetCoordinates(coords);
        EntProtoId? result = null;
        var minDistance = RitualRadius * RitualRadius;
        foreach (var (id, center) in rule.Comp.RitualAreaPositions)
        {
            if (!rule.Comp.RitualAreas.Contains(id) || net.NetEntity != center.NetEntity)
                continue;

            var distance = Vector2.DistanceSquared(net.Position, center.Position);
            if (distance > minDistance)
                continue;

            minDistance = distance;
            result = id;
        }
        if (result != null)
            return result;

        // Never allow a fallback on shuttles, other stations, or empty space.
        if (rule.Comp.RitualAreas.Contains(FallbackArea) &&
            TryComp<MapGridComponent>(coords.EntityId, out var grid) &&
            _station.GetOwningStation(coords.EntityId) == rule.Comp.Station &&
            !_map.GetTileRef((coords.EntityId, grid), coords).Tile.IsEmpty)
            return FallbackArea;

        return null;
    }

    public string GetAreaName(EntProtoId id)
    {
        if (id == FallbackArea)
            return Loc.GetString("cult-ritual-area-fallback");

        if (ProtoMan.Index(id).TryGetComponent<NavMapBeaconComponent>(out var beacon, EntityManager.ComponentFactory)
            && beacon.DefaultText is { } text)
            return Loc.GetString(text);

        return ProtoMan.Index(id).Name;
    }
}
