// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Server.Administration.Logs;
using Content.Server.Administration.Managers;
using Content.Server.Antag.Components;
using Content.Server.Ghost.Roles.Components;
using Content.Server.Station.Systems;
using Content.Shared._Reserve.CCCVars;
using Content.Shared._Reserve.Ghost.Warps;
using Content.Shared.Database;
using Content.Shared.Ghost;
using Content.Shared.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Roles;
using Content.Shared.Roles.Components;
using Content.Shared.Roles.Jobs;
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

    [Dependency] private readonly IAdminLogManager _adminLog = default!;
    [Dependency] private readonly IAdminManager _admin = default!;
    [Dependency] private readonly IConfigurationManager _cfg = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IPlayerManager _player = default!;
    [Dependency] private readonly SharedJobSystem _jobs = default!;
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly StationSystem _station = default!;

    private readonly Dictionary<ProtoId<JobPrototype>, ProtoId<DepartmentPrototype>?> _jobDepartments = new();
    private readonly Dictionary<ICommonSession, TimeSpan> _nextRequest = new();

    private EntityQuery<GhostComponent> _ghostQuery;
    private EntityQuery<GhostRoleComponent> _ghostRoleQuery;
    private EntityQuery<GhostRoleMarkerRoleComponent> _ghostRoleMarkerQuery;
    private EntityQuery<JobRoleComponent> _jobRoleQuery;
    private EntityQuery<MapGridComponent> _gridQuery;
    private EntityQuery<MindRoleComponent> _mindRoleQuery;
    private EntityQuery<MobStateComponent> _mobStateQuery;
    private EntityQuery<SSDIndicatorComponent> _ssdQuery;
    private EntityQuery<StationMemberComponent> _stationMemberQuery;

    private bool _enabled;
    private bool _showAntags;
    private bool _showCrewAntags;
    private bool _showDead;

    public override void Initialize()
    {
        base.Initialize();

        _ghostQuery = GetEntityQuery<GhostComponent>();
        _ghostRoleQuery = GetEntityQuery<GhostRoleComponent>();
        _ghostRoleMarkerQuery = GetEntityQuery<GhostRoleMarkerRoleComponent>();
        _jobRoleQuery = GetEntityQuery<JobRoleComponent>();
        _gridQuery = GetEntityQuery<MapGridComponent>();
        _mindRoleQuery = GetEntityQuery<MindRoleComponent>();
        _mobStateQuery = GetEntityQuery<MobStateComponent>();
        _ssdQuery = GetEntityQuery<SSDIndicatorComponent>();
        _stationMemberQuery = GetEntityQuery<StationMemberComponent>();

        SubscribeNetworkEvent<GhostWarpMenuRequestEvent>(OnRequest);
        SubscribeNetworkEvent<GhostWarpMenuGridWarpRequestEvent>(OnGridWarpRequest);
        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnPrototypesReloaded);

        Subs.CVar(_cfg, CCCVars.GhostWarpMenuEnabled, value => _enabled = value, true);
        Subs.CVar(_cfg, CCCVars.GhostWarpMenuShowAntags, value => _showAntags = value, true);
        Subs.CVar(_cfg, CCCVars.GhostWarpMenuShowCrewAntags, value => _showCrewAntags = value, true);
        Subs.CVar(_cfg, CCCVars.GhostWarpMenuShowDead, value => _showDead = value, true);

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
        return new GhostWarpMenuStateEvent(GetLocations(showAntags), players, showAntags);
    }

    private List<GhostWarpMenuLocation> GetLocations(bool showAntags)
    {
        var groups = new Dictionary<EntityUid, GhostWarpMenuLocation>();
        var antagMaps = new HashSet<MapId>();
        var antagGrids = new HashSet<EntityUid>();

        // Grids loaded by antag rules (nukie outpost, wizard den...) would reveal those antags by their name.
        if (!showAntags)
        {
            var rules = EntityQueryEnumerator<RuleGridsComponent, AntagSelectionComponent>();
            while (rules.MoveNext(out var ruleGrids, out _))
            {
                if (ruleGrids.Map is { } ruleMap)
                    antagMaps.Add(ruleMap);

                antagGrids.UnionWith(ruleGrids.MapGrids);
            }
        }

        var points = AllEntityQuery<WarpPointComponent, TransformComponent>();
        while (points.MoveNext(out var uid, out var warp, out var xform))
        {
            if (IsAntagLocation(xform, antagMaps, antagGrids))
                continue;

            EntityUid owner;
            var isStation = false;

            if (xform.GridUid is { } grid)
                (owner, isStation) = GetGridOwner(grid);
            else if (xform.MapUid is { } map)
                owner = map;
            else
                continue;

            if (!groups.TryGetValue(owner, out var group))
            {
                group = new GhostWarpMenuLocation(Name(owner), isStation);
                groups.Add(owner, group);
            }

            group.Points.Add(new GhostWarpMenuPoint(GetNetEntity(uid), warp.Location ?? Name(uid)));
        }

        // Named grids without warp points still get a single warp to their centre.
        var grids = AllEntityQuery<MapGridComponent, MetaDataComponent, TransformComponent>();
        while (grids.MoveNext(out var gridUid, out _, out var meta, out var gridXform))
        {
            if (IsAntagLocation(gridXform, antagMaps, antagGrids))
                continue;

            var (owner, isStation) = GetGridOwner(gridUid);
            if (groups.ContainsKey(owner) || !isStation && meta.EntityName == DefaultGridName)
                continue;

            var target = isStation ? _station.GetLargestGrid(owner) ?? gridUid : gridUid;
            var group = new GhostWarpMenuLocation(Name(owner), isStation);
            group.Points.Add(new GhostWarpMenuPoint(GetNetEntity(target), Name(owner), GridCenter: true));
            groups.Add(owner, group);
        }

        return new List<GhostWarpMenuLocation>(groups.Values);
    }

    private static bool IsAntagLocation(TransformComponent xform, HashSet<MapId> antagMaps, HashSet<EntityUid> antagGrids)
    {
        return antagMaps.Contains(xform.MapID) || xform.GridUid is { } grid && antagGrids.Contains(grid);
    }

    private (EntityUid Owner, bool IsStation) GetGridOwner(EntityUid grid)
    {
        return _stationMemberQuery.TryComp(grid, out var member) && Exists(member.Station)
            ? (member.Station, true)
            : (grid, false);
    }

    private List<GhostWarpMenuPlayer> GetPlayers(EntityUid except, bool showAntags, bool showCrewAntags, bool showDead)
    {
        var players = new List<GhostWarpMenuPlayer>();
        var query = EntityQueryEnumerator<MindComponent>();

        while (query.MoveNext(out var mind))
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

                if (job == null && roleComp.JobPrototype != null && _jobRoleQuery.HasComp(role))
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
