// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Shuttles.Components;
using Content.Shared.Atmos;
using Content.Shared.Maps;
using Content.Server.Heretic.Abilities;
using Content.Server.Heretic.Components.PathSpecific;
using Content.Shared._Reserve.Heretic.Events;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Timing;

using Content.Shared.Heretic;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Rust;

namespace Content.Server._Shitcode.Heretic.EntitySystems.PathSpecific;

/* Reserve: removed
public sealed class RustSpreaderSystem : EntitySystem
*/
public sealed partial class RustSpreaderSystem : EntitySystem // Reserve: Trauma heretic
{
/* Reserve: removed
    [Dependency] private readonly ITileDefinitionManager _tileDefinitionManager = default!;
*/
    // Reserve start: Trauma heretic
    [Dependency] private ITileDefinitionManager _tiles = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private HereticAbilitySystem _ability = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedTransformSystem _xform = default!;
    [Dependency] private EntityQuery<DockingComponent> _dockQuery = default!;
    [Dependency] private EntityQuery<MapGridComponent> _gridQuery = default!;
    // Reserve end

/* Reserve: removed
    // [Dependency] private readonly EntityLookupSystem _lookup = default!; // Reserve edit: Fix warnings
    [Dependency] private readonly HereticAbilitySystem _ability = default!;
    [Dependency] private readonly SharedMapSystem _map = default!;
    [Dependency] private readonly SharedTransformSystem _xform = default!;

    private const float RustSpreadInterval = 2f;
    private float _accumulator;
*/
    // Reserve start: Trauma heretic
    private static readonly TimeSpan RustSpreadInterval = TimeSpan.FromSeconds(2);
    private TimeSpan _nextUpdate = TimeSpan.Zero;
    // Reserve end

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<RustSpreaderComponent, MapInitEvent>(OnInit);
/* Reserve: removed

        SubscribeLocalEvent<RustbringerComponent, MobStateChangedEvent>(OnStateChanged);
*/
        SubscribeLocalEvent<RustSpreaderComponent, HereticStateChangedEvent>(OnStateChanged); // Reserve: Trauma heretic
    }

/* Reserve: removed
    private void OnStateChanged(Entity<RustbringerComponent> ent, ref MobStateChangedEvent args)
*/
    private void OnStateChanged(Entity<RustSpreaderComponent> ent, ref HereticStateChangedEvent args) // Reserve: Trauma heretic
    {
/* Reserve: removed
        if (!Exists(ent.Comp.RustSpreader) || !TryComp(ent.Comp.RustSpreader, out RustSpreaderComponent? spreader))
            return;

        spreader.Paused = args.NewMobState == MobState.Dead;
*/
        ent.Comp.Paused = args.IsDead; // Reserve: Trauma heretic
    }

    private void OnInit(Entity<RustSpreaderComponent> ent, ref MapInitEvent args)
    {
        var coords = _xform.GetMapCoordinates(ent.Owner);
        if (!_map.TryFindGridAt(coords, out var gridUid, out var grid))
        {
            QueueDel(ent);
            return;
        }

        var tile = _map.GetTileRef((gridUid, grid), coords);
        ent.Comp.TilesToRust.Enqueue(tile);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

/* Reserve: removed
        _accumulator += frameTime;
*/
        var now = _timing.CurTime; // Reserve: Trauma heretic

/* Reserve: removed
        if (_accumulator < RustSpreadInterval)
*/
        if (_nextUpdate > now) // Reserve: Trauma heretic
            return;

/* Reserve: removed
        _accumulator = 0f;

        var gridQuery = GetEntityQuery<MapGridComponent>();
        var dockQuery = GetEntityQuery<DockingComponent>();
        var xformQuery = GetEntityQuery<TransformComponent>();
*/
        _nextUpdate = now + RustSpreadInterval; // Reserve: Trauma heretic

        var query = EntityQueryEnumerator<RustSpreaderComponent>();
        while (query.MoveNext(out var spreader))
        {
            if (spreader.Paused)
                continue;

            List<EntityUid> toRemove = new();
            foreach (var ent in spreader.AffectedDocks)
            {
/* Reserve: removed
                if (!Exists(ent) || !dockQuery.TryGetComponent(ent, out var dock))
*/
                if (!Exists(ent) || !_dockQuery.TryComp(ent, out var dock)) // Reserve: Trauma heretic
                {
                    toRemove.Add(ent);
                    continue;
                }

                if (!dock.Docked ||
/* Reserve: removed
                    !xformQuery.TryGetComponent(dock.DockedWith, out var dockedXform) ||
                    !gridQuery.TryComp(dockedXform.GridUid, out var dockedGrid))
*/
                    // Reserve start: Trauma heretic
                    !TryComp(dock.DockedWith, out TransformComponent? dockedXform) ||
                    !_gridQuery.TryComp(dockedXform.GridUid, out var dockedGrid))
                    // Reserve end
                    continue;

                var neighborPos = _map.CoordinatesToTile(dockedXform.GridUid.Value,
                    dockedGrid,
                    dockedXform.Coordinates);

                var neighbor = _map.GetTileRef(dockedXform.GridUid.Value, dockedGrid, neighborPos);
                if (neighbor.Tile.IsEmpty || spreader.ProcessedTiles.Contains(neighbor))
                    continue;

                spreader.TilesToRust.Enqueue(neighbor);
                spreader.ProcessedTiles.Add(neighbor);
            }

            foreach (var remove in toRemove)
            {
                spreader.AffectedDocks.Remove(remove);
            }

            var count = spreader.AmountToRust;
            for (var i = 0; i < count; i++)
            {
                if (spreader.TilesToRust.Count == 0)
                    break;

                var tile = spreader.TilesToRust.Dequeue();

/* Reserve: removed
                if (!gridQuery.TryComp(tile.GridUid, out var mapGrid))
*/
                if (!_gridQuery.TryComp(tile.GridUid, out var mapGrid)) // Reserve: Trauma heretic
                    continue;

                // In case tile has changed
                tile = _map.GetTileRef(tile.GridUid, mapGrid, tile.GridIndices);
                spreader.ProcessedTiles.Add(tile);

/* Reserve: removed
                var ourEnts = _map.GetAnchoredEntitiesEnumerator(tile.GridUid, mapGrid, tile.GridIndices);
*/
                var ourEnts = _map.GetAnchoredEntities(tile.GridUid, mapGrid, tile.GridIndices); // Reserve: Trauma heretic
                List<EntityUid> toRust = new();
                while (ourEnts.MoveNext(out var ent))
                {
/* Reserve: removed
                    if (dockQuery.TryGetComponent(ent.Value, out var dock))
*/
                    if (_dockQuery.HasComp(ent.Value)) // Reserve: Trauma heretic
                        spreader.AffectedDocks.Add(ent.Value);
                    else
                        toRust.Add(ent.Value);
                }

                foreach (var ent in toRust)
                {
                    _ability.TryMakeRustWall(ent);
                }

                for (var j = 0; j < 4; j++)
                {
                    var atmosDir = (AtmosDirection) (1 << j);
                    var neighborPos = tile.GridIndices.Offset(atmosDir);
                    var neighbor = _map.GetTileRef(tile.GridUid, mapGrid, neighborPos);

                    if (neighbor.Tile.IsEmpty || spreader.ProcessedTiles.Contains(neighbor))
                        continue;

                    spreader.TilesToRust.Enqueue(neighbor);
                    spreader.ProcessedTiles.Add(neighbor);
                }

/* Reserve: removed
                var tileDef = (ContentTileDefinition) _tileDefinitionManager[tile.Tile.TypeId];
*/
                var tileDef = (ContentTileDefinition) _tiles[tile.Tile.TypeId]; // Reserve: Trauma heretic

                if (_ability.CanRustTile(tileDef))
                    _ability.MakeRustTile(tile.GridUid, mapGrid, tile, spreader.TileRune);
            }

            if (spreader.TilesToRust.Count > 0)
                spreader.AmountToRust += 4;
        }
    }
}
