// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Server.Administration.Logs;
using Content.Server.Administration.Managers;
using Content.Server.Antag.Components;
using Content.Server.Cargo.Components;
using Content.Server.Ghost.Roles.Components;
using Content.Server.Salvage.Expeditions;
using Content.Server.Salvage.Magnet;
using Content.Server.Shuttles.Components;
using Content.Server.Station.Systems;
using Content.Shared._Lavaland.Procedural.Components;
using Content.Shared._Lavaland.Shuttles.Components;
using Content.Shared._Reserve.CCCVars;
using Content.Shared._Reserve.Ghost.Warps;
using Content.Shared.Database;
using Content.Shared.Ghost;
using Content.Shared.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Parallax.Biomes;
using Content.Shared.Roles;
using Content.Shared.Roles.Components;
using Content.Shared.Roles.Jobs;
using Content.Shared.Shuttles.Components;
using Content.Shared.SSDIndicator;
using Content.Shared.Station.Components;
using Content.Shared.Warps;
using Robust.Server.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Enums;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Reserve.Ghost.Warps;

/// <summary>
/// Builds the contents of the tabbed ghost warp menu on request.
/// </summary>
public sealed class GhostWarpMenuSystem : EntitySystem
{
    private static readonly TimeSpan RequestCooldown = TimeSpan.FromSeconds(1);

    /// <summary>
    /// The name the engine gives grids nobody named, usually debris.
    /// </summary>
    private const string DefaultGridName = "grid";

    private enum LocationKind : byte
    {
        Place,
        Station,
        Region,
    }

    /// <summary>
    /// Regions with no entity of their own to name them.
    /// </summary>
    private enum Region : byte
    {
        None,
        Salvage,
        Planets,
        Antagonists,
        Shuttles,
    }

    [Dependency] private readonly IAdminLogManager _adminLog = default!;
    [Dependency] private readonly IAdminManager _admin = default!;
    [Dependency] private readonly IConfigurationManager _cfg = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IPlayerManager _player = default!;
    [Dependency] private readonly SharedJobSystem _jobs = default!;
    [Dependency] private readonly SharedMapSystem _map = default!;
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly StationSystem _station = default!;

    private readonly Dictionary<ProtoId<JobPrototype>, ProtoId<DepartmentPrototype>?> _jobDepartments = new();
    private readonly Dictionary<ICommonSession, TimeSpan> _nextRequest = new();

    private EntityQuery<AntagSelectionComponent> _antagSelectionQuery;
    private EntityQuery<ArrivalsShuttleComponent> _arrivalsShuttleQuery;
    private EntityQuery<BiomeComponent> _biomeQuery;
    private EntityQuery<EmergencyShuttleComponent> _emergencyShuttleQuery;
    private EntityQuery<EscapePodComponent> _escapePodQuery;
    private EntityQuery<SalvageExpeditionComponent> _expeditionQuery;
    private EntityQuery<GhostComponent> _ghostQuery;
    private EntityQuery<GhostRoleComponent> _ghostRoleQuery;
    private EntityQuery<GhostRoleMarkerRoleComponent> _ghostRoleMarkerQuery;
    private EntityQuery<IFFComponent> _iffQuery;
    private EntityQuery<JobRoleComponent> _jobRoleQuery;
    private EntityQuery<LavalandMapComponent> _lavalandMapQuery;
    private EntityQuery<MapGridComponent> _gridQuery;
    private EntityQuery<MindRoleComponent> _mindRoleQuery;
    private EntityQuery<MobStateComponent> _mobStateQuery;
    private EntityQuery<SSDIndicatorComponent> _ssdQuery;
    private EntityQuery<StationMemberComponent> _stationMemberQuery;
    private EntityQuery<TradeStationComponent> _tradeStationQuery;

    private bool _enabled;
    private bool _showAntags;
    private bool _showCrewAntags;
    private bool _showDead;
    private bool _showGhosts;
    private bool _showAdminGhosts;

    public override void Initialize()
    {
        base.Initialize();

        _antagSelectionQuery = GetEntityQuery<AntagSelectionComponent>();
        _arrivalsShuttleQuery = GetEntityQuery<ArrivalsShuttleComponent>();
        _biomeQuery = GetEntityQuery<BiomeComponent>();
        _emergencyShuttleQuery = GetEntityQuery<EmergencyShuttleComponent>();
        _escapePodQuery = GetEntityQuery<EscapePodComponent>();
        _expeditionQuery = GetEntityQuery<SalvageExpeditionComponent>();
        _ghostQuery = GetEntityQuery<GhostComponent>();
        _ghostRoleQuery = GetEntityQuery<GhostRoleComponent>();
        _ghostRoleMarkerQuery = GetEntityQuery<GhostRoleMarkerRoleComponent>();
        _iffQuery = GetEntityQuery<IFFComponent>();
        _jobRoleQuery = GetEntityQuery<JobRoleComponent>();
        _lavalandMapQuery = GetEntityQuery<LavalandMapComponent>();
        _gridQuery = GetEntityQuery<MapGridComponent>();
        _mindRoleQuery = GetEntityQuery<MindRoleComponent>();
        _mobStateQuery = GetEntityQuery<MobStateComponent>();
        _ssdQuery = GetEntityQuery<SSDIndicatorComponent>();
        _stationMemberQuery = GetEntityQuery<StationMemberComponent>();
        _tradeStationQuery = GetEntityQuery<TradeStationComponent>();

        SubscribeNetworkEvent<GhostWarpMenuRequestEvent>(OnRequest);
        SubscribeNetworkEvent<GhostWarpMenuGridWarpRequestEvent>(OnGridWarpRequest);
        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnPrototypesReloaded);

        Subs.CVar(_cfg, CCCVars.GhostWarpMenuEnabled, value => _enabled = value, true);
        Subs.CVar(_cfg, CCCVars.GhostWarpMenuShowAntags, value => _showAntags = value, true);
        Subs.CVar(_cfg, CCCVars.GhostWarpMenuShowCrewAntags, value => _showCrewAntags = value, true);
        Subs.CVar(_cfg, CCCVars.GhostWarpMenuShowDead, value => _showDead = value, true);
        Subs.CVar(_cfg, CCCVars.GhostWarpMenuShowGhosts, value => _showGhosts = value, true);
        Subs.CVar(_cfg, CCCVars.GhostWarpMenuShowAdminGhosts, value => _showAdminGhosts = value, true);

        _player.PlayerStatusChanged += OnPlayerStatusChanged;
    }

    public override void Shutdown()
    {
        base.Shutdown();

        _player.PlayerStatusChanged -= OnPlayerStatusChanged;
    }

    private void OnPlayerStatusChanged(object? sender, SessionStatusEventArgs args)
    {
        if (args.NewStatus == SessionStatus.Disconnected)
            _nextRequest.Remove(args.Session);
    }

    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (args.WasModified<JobPrototype>() || args.WasModified<DepartmentPrototype>())
            _jobDepartments.Clear();
    }

    private void OnRequest(GhostWarpMenuRequestEvent msg, EntitySessionEventArgs args)
    {
        if (!_enabled)
            return;

        var session = args.SenderSession;
        if (session.AttachedEntity is not { Valid: true } ghost || !_ghostQuery.HasComp(ghost))
        {
            Log.Warning($"User {session.Name} sent a {nameof(GhostWarpMenuRequestEvent)} without being a ghost.");
            return;
        }

        var now = _timing.RealTime;
        if (_nextRequest.TryGetValue(session, out var next) && now < next)
            return;

        _nextRequest[session] = now + RequestCooldown;
        RaiseNetworkEvent(BuildState(ghost, _admin.IsAdmin(session)), session.Channel);
    }

    private void OnGridWarpRequest(GhostWarpMenuGridWarpRequestEvent msg, EntitySessionEventArgs args)
    {
        if (!_enabled)
            return;

        var session = args.SenderSession;
        if (session.AttachedEntity is not { Valid: true } ghost || !_ghostQuery.HasComp(ghost))
        {
            Log.Warning($"User {session.Name} sent a {nameof(GhostWarpMenuGridWarpRequestEvent)} without being a ghost.");
            return;
        }

        if (!TryGetEntity(msg.Grid, out var grid) || !_gridQuery.TryComp(grid, out var gridComp))
            return;

        _adminLog.Add(LogType.GhostWarp, $"{ToPrettyString(ghost)} ghost warped to {ToPrettyString(grid)}");

        var xform = Transform(ghost);
        _transform.SetCoordinates(ghost, xform, new EntityCoordinates(grid.Value, gridComp.LocalAABB.Center));
        _transform.AttachToGridOrMap(ghost, xform);
        if (TryComp<PhysicsComponent>(ghost, out var physics))
            _physics.SetLinearVelocity(ghost, Vector2.Zero, body: physics);
    }

    /// <param name="admin">Active admins see everything the admin player list shows, regardless of CVars.</param>
    public GhostWarpMenuStateEvent BuildState(EntityUid ghost, bool admin = false)
    {
        var showAntags = admin || _showAntags;
        var players = GetPlayers(ghost, showAntags, admin || _showCrewAntags, admin || _showDead);
        var showGhosts = admin || _showGhosts;
        var ghosts = showGhosts ? GetGhosts(ghost, admin || _showAdminGhosts) : new List<GhostWarpMenuGhost>();
        return new GhostWarpMenuStateEvent(GetLocations(showAntags), players, ghosts, showAntags, showGhosts);
    }

    /// <summary>
    /// Ghosts of players who are online. Admin ghosts are told apart by being able to interact.
    /// </summary>
    private List<GhostWarpMenuGhost> GetGhosts(EntityUid except, bool showAdminGhosts)
    {
        var ghosts = new List<GhostWarpMenuGhost>();
        var query = EntityQueryEnumerator<GhostComponent, ActorComponent>();
        while (query.MoveNext(out var uid, out var ghost, out _))
        {
            if (uid == except || TerminatingOrDeleted(uid))
                continue;

            if (ghost.CanGhostInteract && !showAdminGhosts)
                continue;

            ghosts.Add(new GhostWarpMenuGhost(GetNetEntity(uid), Name(uid), ghost.CanGhostInteract));
        }

        return ghosts;
    }

    private List<GhostWarpMenuLocation> GetLocations(bool showAntags)
    {
        var groups = new Dictionary<(EntityUid, Region), GhostWarpMenuLocation>();
        var ownEntries = new HashSet<(EntityUid, Region)>();
        var gridsWithPoints = new HashSet<EntityUid>();
        var sources = new LocationSources { ShowAntags = showAntags };

        // Places loaded by game rules: nukie outpost, pirate ship, wizard den...
        var rules = EntityQueryEnumerator<RuleGridsComponent>();
        while (rules.MoveNext(out var ruleUid, out var ruleGrids))
        {
            if (_antagSelectionQuery.HasComp(ruleUid))
                sources.Antag.Add(ruleGrids);
            else
                sources.Rule.Add(ruleGrids);
        }

        var magnets = EntityQueryEnumerator<SalvageMagnetDataComponent>();
        while (magnets.MoveNext(out var magnet))
        {
            if (magnet.ActiveEntities != null)
                sources.MagnetGrids.UnionWith(magnet.ActiveEntities);
        }

        var centcomms = AllEntityQuery<StationCentcommComponent>();
        while (centcomms.MoveNext(out var centcomm))
        {
            if (centcomm.Entity is not { } centcommGrid)
                continue;

            sources.CentcommGrids.Add(centcommGrid);
            if (_stationMemberQuery.TryComp(centcommGrid, out var centcommMember))
                sources.CentcommGrids.Add(centcommMember.Station);
        }

        var consoles = AllEntityQuery<ShuttleConsoleComponent, TransformComponent>();
        while (consoles.MoveNext(out _, out var consoleXform))
        {
            if (consoleXform.GridUid is { } consoleGrid)
                sources.PilotedGrids.Add(consoleGrid);
        }

        // The Lavaland mining shuttle is flown from a docking console instead.
        var dockingShuttles = AllEntityQuery<DockingShuttleComponent>();
        while (dockingShuttles.MoveNext(out var dockingShuttle, out _))
        {
            sources.PilotedGrids.Add(dockingShuttle);
        }

        var arrivals = AllEntityQuery<ArrivalsSourceComponent, TransformComponent>();
        while (arrivals.MoveNext(out _, out var arrivalsXform))
        {
            if (arrivalsXform.MapUid is { } arrivalsMap)
                sources.ArrivalsMap ??= arrivalsMap;
        }

        var points = AllEntityQuery<WarpPointComponent, TransformComponent>();
        while (points.MoveNext(out var uid, out var warp, out var xform))
        {
            if (GetLocationOwner(xform, sources) is not { } owner)
                continue;

            var key = (owner.Owner, owner.Region);
            var name = warp.Location ?? Name(uid);

            // A region holds many places, so its points also name the place they are on.
            if (owner.Kind == LocationKind.Region && xform.GridUid is { } grid)
            {
                gridsWithPoints.Add(grid);
                var gridName = Name(grid);
                if (grid != owner.Owner && gridName.Length > 0 && gridName != name)
                    name = Loc.GetString("ghost-warp-menu-group-entry", ("group", gridName), ("entry", name));
            }
            else
            {
                ownEntries.Add(key);
            }

            GetGroup(groups, owner, sources).Points.Add(new GhostWarpMenuPoint(GetNetEntity(uid), name));
        }

        // Named grids without warp points still get a single warp to their centre.
        var grids = AllEntityQuery<MapGridComponent, MetaDataComponent, TransformComponent>();
        while (grids.MoveNext(out var gridUid, out _, out var meta, out var gridXform))
        {
            if (GetLocationOwner(gridXform, sources) is not { } owner)
                continue;

            var key = (owner.Owner, owner.Region);
            switch (owner.Kind)
            {
                case LocationKind.Station:
                    if (!ownEntries.Add(key))
                        continue;

                    var target = _station.GetLargestGrid(owner.Owner) ?? gridUid;
                    GetGroup(groups, owner, sources).Points.Add(new GhostWarpMenuPoint(GetNetEntity(target), Name(owner.Owner), GridCenter: true));
                    break;
                case LocationKind.Region:
                    // A planet holding a region is its group, not an entry of it.
                    if (gridUid == owner.Owner || gridsWithPoints.Contains(gridUid) || meta.EntityName == DefaultGridName)
                        continue;

                    GetGroup(groups, owner, sources).Points.Add(new GhostWarpMenuPoint(GetNetEntity(gridUid), meta.EntityName, GridCenter: true));
                    break;
                default:
                    if (meta.EntityName == DefaultGridName || !ownEntries.Add(key))
                        continue;

                    GetGroup(groups, owner, sources).Points.Add(new GhostWarpMenuPoint(GetNetEntity(gridUid), meta.EntityName, GridCenter: true));
                    break;
            }
        }

        return new List<GhostWarpMenuLocation>(groups.Values);
    }

    private GhostWarpMenuLocation GetGroup(Dictionary<(EntityUid, Region), GhostWarpMenuLocation> groups, LocationOwner owner, LocationSources sources)
    {
        if (groups.TryGetValue((owner.Owner, owner.Region), out var group))
            return group;

        var name = owner.Region switch
        {
            Region.Salvage => Loc.GetString("ghost-warp-menu-salvage"),
            Region.Planets => Loc.GetString("ghost-warp-menu-planets"),
            Region.Antagonists => Loc.GetString("ghost-warp-menu-antagonists"),
            Region.Shuttles => Loc.GetString("ghost-warp-menu-shuttles"),
            // The map file names it in English only.
            _ when sources.CentcommGrids.Contains(owner.Owner) => Loc.GetString("map-name-centcomm"),
            _ => Name(owner.Owner),
        };

        group = new GhostWarpMenuLocation(name, owner.Kind == LocationKind.Station);
        groups.Add((owner.Owner, owner.Region), group);
        return group;
    }

    /// <summary>
    /// Picks the menu group of a place: its station, a region like lavaland or salvage, or the place itself.
    /// </summary>
    private LocationOwner? GetLocationOwner(TransformComponent xform, LocationSources sources)
    {
        var grid = xform.GridUid;

        // Paused maps only store grids for later, like the event shuttle preloader.
        if (xform.MapUid is not { } map || _map.IsPaused(xform.MapID))
            return null;

        // Antag places would reveal those antags by their name.
        if (sources.Antag.Contains(xform))
        {
            return sources.ShowAntags
                ? new LocationOwner(EntityUid.Invalid, LocationKind.Region, Region.Antagonists)
                : null;
        }

        if (_emergencyShuttleQuery.HasComp(grid))
            return new LocationOwner(EntityUid.Invalid, LocationKind.Region, Region.Shuttles);

        // The trade station joins the station only to be reachable by cargo.
        if (_tradeStationQuery.HasComp(grid))
            return new LocationOwner(grid.Value, LocationKind.Place);

        if (grid != null && _stationMemberQuery.TryComp(grid, out var member) && Exists(member.Station))
        {
            return IsStationShuttle(grid.Value, member.Station, sources)
                ? new LocationOwner(EntityUid.Invalid, LocationKind.Region, Region.Shuttles)
                : new LocationOwner(member.Station, LocationKind.Station);
        }

        if (sources.ArrivalsMap is { } arrivalsMap && (map == arrivalsMap || _arrivalsShuttleQuery.HasComp(grid)))
            return new LocationOwner(arrivalsMap, LocationKind.Region);

        if (_lavalandMapQuery.HasComp(map))
            return new LocationOwner(map, LocationKind.Region);

        // Game rule ships hide their radar label too, but they are not salvage.
        if (sources.Rule.Contains(xform))
            return new LocationOwner(grid ?? map, LocationKind.Place);

        if (_expeditionQuery.HasComp(map)
            || grid != null && (sources.MagnetGrids.Contains(grid.Value) || IsHiddenGrid(grid.Value)))
            return new LocationOwner(EntityUid.Invalid, LocationKind.Region, Region.Salvage);

        if (_biomeQuery.HasComp(map))
            return new LocationOwner(EntityUid.Invalid, LocationKind.Region, Region.Planets);

        return new LocationOwner(grid ?? map, LocationKind.Place);
    }

    /// <summary>
    /// Cargo, salvage, mining and other shuttles of a station: its smaller grids that can be piloted.
    /// Escape pods stay with the station, they hold its beacons.
    /// </summary>
    private bool IsStationShuttle(EntityUid grid, EntityUid station, LocationSources sources)
    {
        if (!sources.PilotedGrids.Contains(grid) || _escapePodQuery.HasComp(grid))
            return false;

        if (!sources.LargestGrids.TryGetValue(station, out var largest))
        {
            largest = _station.GetLargestGrid(station);
            sources.LargestGrids[station] = largest;
        }

        return grid != largest;
    }

    /// <summary>
    /// Space ruins and wrecks spawned around the station hide their label from radar.
    /// </summary>
    private bool IsHiddenGrid(EntityUid grid)
    {
        return _iffQuery.TryComp(grid, out var iff) && (iff.Flags & IFFFlags.HideLabel) != 0;
    }

    private readonly record struct LocationOwner(EntityUid Owner, LocationKind Kind, Region Region = Region.None);

    private sealed class LocationSources
    {
        public readonly LocationSet Antag = new();
        public readonly LocationSet Rule = new();
        public readonly HashSet<EntityUid> MagnetGrids = new();
        public readonly HashSet<EntityUid> CentcommGrids = new();
        public readonly HashSet<EntityUid> PilotedGrids = new();
        public readonly Dictionary<EntityUid, EntityUid?> LargestGrids = new();
        public EntityUid? ArrivalsMap;
        public bool ShowAntags;
    }

    private sealed class LocationSet
    {
        private readonly HashSet<MapId> _maps = new();
        private readonly HashSet<EntityUid> _grids = new();

        public void Add(RuleGridsComponent rule)
        {
            if (rule.Map is { } map)
                _maps.Add(map);

            _grids.UnionWith(rule.MapGrids);
        }

        public bool Contains(TransformComponent xform)
        {
            return _maps.Contains(xform.MapID) || xform.GridUid is { } grid && _grids.Contains(grid);
        }
    }

    private List<GhostWarpMenuPlayer> GetPlayers(EntityUid except, bool showAntags, bool showCrewAntags, bool showDead)
    {
        var players = new List<GhostWarpMenuPlayer>();

        var offStationMinds = new HashSet<EntityUid>();
        var rules = EntityQueryEnumerator<AntagSelectionComponent, RuleGridsComponent>();
        while (rules.MoveNext(out var selection, out _))
        {
            foreach (var (assigned, _) in selection.AssignedMinds)
            {
                offStationMinds.Add(assigned);
            }
        }

        var query = EntityQueryEnumerator<MindComponent>();

        while (query.MoveNext(out var mindUid, out var mind))
        {
            if (mind.OwnedEntity is not { Valid: true } body
                || body == except
                || _ghostQuery.HasComp(body)
                || !_mobStateQuery.TryComp(body, out var mobState)
                || TerminatingOrDeleted(body))
                continue;

            var state = mobState.CurrentState switch
            {
                MobState.Critical => GhostWarpMenuPlayerState.Critical,
                MobState.Dead => GhostWarpMenuPlayerState.Dead,
                _ => GhostWarpMenuPlayerState.Alive,
            };

            if (state == GhostWarpMenuPlayerState.Dead && !showDead)
                continue;

            ProtoId<JobPrototype>? job = null;
            ProtoId<AntagPrototype>? antag = null;
            var antagWeight = int.MinValue;
            var isAntag = false;
            var isGhostRole = false;

            foreach (var role in mind.MindRoleContainer.ContainedEntities)
            {
                if (_ghostRoleMarkerQuery.HasComp(role))
                    isGhostRole = true;

                if (!_mindRoleQuery.TryComp(role, out var roleComp))
                    continue;

                if (job == null && roleComp.JobPrototype != null && _jobRoleQuery.HasComp(role) && !offStationMinds.Contains(mindUid))
                    job = roleComp.JobPrototype;

                if (!roleComp.Antag)
                    continue;

                isAntag = true;
                if (roleComp.AntagPrototype != null && roleComp.SortWeight > antagWeight)
                {
                    antag = roleComp.AntagPrototype;
                    antagWeight = roleComp.SortWeight;
                }
            }

            // Hidden antags must not be revealed in any way: non-crew ones are left out,
            // crew ones stay as plain crew since their absence would give them away.
            if (isAntag && !showAntags && job == null)
                continue;

            if (isAntag && (!showAntags || job != null && !showCrewAntags))
            {
                isAntag = false;
                antag = null;
            }

            string? ghostRole = null;
            if (isGhostRole)
                ghostRole = _ghostRoleQuery.TryComp(body, out var ghostRoleComp) ? ghostRoleComp.RoleName : Name(body);

            players.Add(new GhostWarpMenuPlayer(
                GetNetEntity(body),
                Name(body),
                state,
                _ssdQuery.TryComp(body, out var ssd) && ssd.IsSSD,
                job,
                job is { } jobId ? GetDepartment(jobId) : null,
                isAntag,
                antag,
                ghostRole));
        }

        return players;
    }

    private ProtoId<DepartmentPrototype>? GetDepartment(ProtoId<JobPrototype> job)
    {
        if (_jobDepartments.TryGetValue(job, out var department))
            return department;

        department = _jobs.TryGetLowestWeightDepartment(job, out var proto) ? proto.ID : null;
        _jobDepartments[job] = department;
        return department;
    }
}
