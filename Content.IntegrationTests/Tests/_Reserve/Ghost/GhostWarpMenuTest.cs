// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.Server._Reserve.Ghost.Warps;
using Content.Server.Antag.Components;
using Content.Server.GameTicking.Rules;
using Content.Server.Mind;
using Content.Server.Roles;
using Content.Server.Station.Systems;
using Content.Shared._Lavaland.Shuttles.Components;
using Content.Shared._Reserve.CCCVars;
using Content.Shared._Reserve.Ghost.Warps;
using Content.Shared.Ghost;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Shuttles.Components;
using Content.Shared.Shuttles.Systems;
using Content.Shared.Station.Components;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;

namespace Content.IntegrationTests.Tests._Reserve.Ghost;

[TestFixture]
public sealed class GhostWarpMenuTest
{
    [Test]
    public async Task StateSortsPlayersAndLocations()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var cfg = server.ResolveDependency<IConfigurationManager>();
        var map = await pair.CreateTestMap();

        EntityUid ghost = default, engineer = default, traitor = default, nukie = default, pirate = default, ghostRole = default, dead = default, warp = default;
        EntityUid namedGrid = default, unnamedGrid = default, antagGrid = default, ruinA = default, ruinB = default;
        EntityUid miningShuttle = default;

        await server.WaitPost(() =>
        {
            var minds = entMan.System<MindSystem>();
            var roles = entMan.System<RoleSystem>();

            EntityUid SpawnPlayer(string? job, params string[] mindRoles)
            {
                var uid = entMan.SpawnAttachedTo("MobHuman", map.GridCoords);
                var mind = minds.CreateMind(null, "Test");
                minds.TransferTo(mind, uid);
                if (job != null)
                    roles.MindAddJobRole(mind, silent: true, jobPrototype: job);
                foreach (var role in mindRoles)
                {
                    roles.MindAddRole(mind, role, silent: true);
                }

                return uid;
            }

            ghost = entMan.SpawnAttachedTo("MobObserver", map.GridCoords);
            engineer = SpawnPlayer("StationEngineer");
            traitor = SpawnPlayer("Passenger", "MindRoleTraitor");
            nukie = SpawnPlayer(null, "MindRoleNukeops");
            ghostRole = SpawnPlayer(null, "MindRoleGhostRoleSoloAntagonist");
            pirate = SpawnPlayer("Botanist", "MindRolePirate");
            dead = SpawnPlayer("Passenger");
            entMan.System<MobStateSystem>().ChangeMobState(dead, MobState.Dead);
            warp = entMan.SpawnAttachedTo("WarpPoint", map.GridCoords);

            var maps = entMan.System<SharedMapSystem>();
            namedGrid = maps.CreateGridEntity(map.MapId);
            entMan.System<MetaDataSystem>().SetEntityName(namedGrid, "Test Shuttle");
            unnamedGrid = maps.CreateGridEntity(map.MapId);

            // Space ruins hide their radar label and belong to the salvage group.
            foreach (var name in new[] { "Ruin A", "Ruin B" })
            {
                EntityUid ruin = maps.CreateGridEntity(map.MapId);
                entMan.System<MetaDataSystem>().SetEntityName(ruin, name);
                entMan.System<SharedShuttleSystem>().AddIFFFlag(ruin, IFFFlags.HideLabel);
                if (ruinA == default)
                    ruinA = ruin;
                else
                    ruinB = ruin;
            }

            // A station whose Lavaland mining shuttle is flown from a docking console, not a shuttle console.
            var plating = new Tile(server.ResolveDependency<ITileDefinitionManager>()["Plating"].TileId);
            var station = entMan.Spawn();
            entMan.AddComponent<StationDataComponent>(station);
            var stationGrid = maps.CreateGridEntity(map.MapId);
            for (var x = 0; x < 4; x++)
            {
                for (var y = 0; y < 4; y++)
                {
                    maps.SetTile(stationGrid, entMan.GetComponent<MapGridComponent>(stationGrid), new Vector2i(x, y), plating);
                }
            }
            miningShuttle = maps.CreateGridEntity(map.MapId);
            maps.SetTile(miningShuttle, entMan.GetComponent<MapGridComponent>(miningShuttle), Vector2i.Zero, plating);
            entMan.System<MetaDataSystem>().SetEntityName(miningShuttle, "Mining Shuttle");
            entMan.AddComponent<DockingShuttleComponent>(miningShuttle);
            var stations = entMan.System<StationSystem>();
            stations.AddGridToStation(station, stationGrid);
            stations.AddGridToStation(station, miningShuttle);

            // Stand-in for an antag rule that loaded its own map, like the nukie outpost.
            var rule = entMan.Spawn();
            entMan.AddComponent<RuleGridsComponent>(rule);
            entMan.AddComponent<AntagSelectionComponent>(rule).AssignedMinds.Add((minds.GetMind(pirate)!.Value, "Pirate"));
            maps.CreateMap(out var antagMapId);
            antagGrid = maps.CreateGridEntity(antagMapId);
            entMan.System<MetaDataSystem>().SetEntityName(antagGrid, "Antag Outpost");
            // Rule ships hide their radar label like ruins do, yet are not salvage.
            entMan.System<SharedShuttleSystem>().AddIFFFlag(antagGrid, IFFFlags.HideLabel);
            var loaded = new RuleLoadedGridsEvent(antagMapId, new List<EntityUid> { antagGrid });
            entMan.EventBus.RaiseLocalEvent(rule, ref loaded);

            cfg.SetCVar(CCCVars.GhostWarpMenuShowAntags, true);
            cfg.SetCVar(CCCVars.GhostWarpMenuShowCrewAntags, false);
            cfg.SetCVar(CCCVars.GhostWarpMenuShowDead, false);
        });

        await server.WaitAssertion(() =>
        {
            var system = entMan.System<GhostWarpMenuSystem>();
            var state = system.BuildState(ghost);
            var players = state.Players.ToDictionary(p => entMan.GetEntity(p.Entity));

            Assert.Multiple(() =>
            {
                Assert.That(players, Does.Not.ContainKey(ghost));
                Assert.That(players, Does.Not.ContainKey(dead));

                Assert.That(players[engineer].Department?.Id, Is.EqualTo("Engineering"));
                Assert.That(players[engineer].IsAntag, Is.False);

                Assert.That(players[traitor].Job?.Id, Is.EqualTo("Passenger"));
                Assert.That(players[traitor].IsAntag, Is.False, "Crew antags must be hidden by default");

                Assert.That(players[nukie].IsAntag, Is.True);
                Assert.That(players[nukie].Antag?.Id, Is.EqualTo("Nukeops"));

                Assert.That(players[pirate].Job, Is.Null, "Antags of rules with their own map are no longer crew");
                Assert.That(players[pirate].IsAntag, Is.True);

                Assert.That(players[ghostRole].IsAntag, Is.True);
                Assert.That(players[ghostRole].GhostRole, Is.Not.Null);

                var location = state.Locations.Single(l => l.Points.Any(p => entMan.GetEntity(p.Entity) == warp));
                Assert.That(location.Name, Is.EqualTo(entMan.GetComponent<MetaDataComponent>(map.Grid).EntityName));

                var shuttle = state.Locations.Single(l => l.Name == "Test Shuttle");
                Assert.That(shuttle.Points, Has.Count.EqualTo(1));
                Assert.That(entMan.GetEntity(shuttle.Points[0].Entity), Is.EqualTo(namedGrid));
                Assert.That(shuttle.Points[0].GridCenter, Is.True);

                Assert.That(state.Locations.SelectMany(l => l.Points).Select(p => entMan.GetEntity(p.Entity)),
                    Does.Not.Contain(unnamedGrid),
                    "Unnamed grids without warp points are debris and must not be listed");
                Assert.That(state.Locations.Any(l => l.Points.Any(p => p.Name == "Antag Outpost")), Is.True,
                    "Antag rule grids show normally while antags are shown");

                var shuttles = state.Locations.Where(l => l.Points.Any(p => entMan.GetEntity(p.Entity) == miningShuttle)).ToList();
                Assert.That(shuttles, Has.Count.EqualTo(1), "The mining shuttle must be listed");
                Assert.That(shuttles[0].Name, Is.EqualTo(Loc.GetString("ghost-warp-menu-shuttles")));
                Assert.That(shuttles[0].IsStation, Is.False);

                var salvage = state.Locations.Where(l => l.Points.Any(p => entMan.GetEntity(p.Entity) == ruinA)).ToList();
                Assert.That(salvage, Has.Count.EqualTo(1));
                Assert.That(salvage[0].Points.Select(p => entMan.GetEntity(p.Entity)), Is.SupersetOf(new[] { ruinA, ruinB }),
                    "Hidden space ruins share one salvage group");
                Assert.That(salvage[0].Points.Any(p => p.Name == "Antag Outpost"), Is.False,
                    "Antag places go into their own group, not salvage");
            });

            cfg.SetCVar(CCCVars.GhostWarpMenuShowCrewAntags, true);
            cfg.SetCVar(CCCVars.GhostWarpMenuShowDead, true);

            state = system.BuildState(ghost);
            players = state.Players.ToDictionary(p => entMan.GetEntity(p.Entity));

            Assert.Multiple(() =>
            {
                Assert.That(players[traitor].IsAntag, Is.True);
                Assert.That(players[dead].State, Is.EqualTo(GhostWarpMenuPlayerState.Dead));
            });

            cfg.SetCVar(CCCVars.GhostWarpMenuShowAntags, false);
            cfg.SetCVar(CCCVars.GhostWarpMenuShowCrewAntags, false);
            cfg.SetCVar(CCCVars.GhostWarpMenuShowDead, false);

            state = system.BuildState(ghost);
            players = state.Players.ToDictionary(p => entMan.GetEntity(p.Entity));

            Assert.Multiple(() =>
            {
                Assert.That(state.ShowAntags, Is.False);
                Assert.That(state.Players.Any(p => p.IsAntag || p.Antag != null), Is.False,
                    "No antag data may be sent while the antag tab is hidden");
                Assert.That(players, Does.Not.ContainKey(nukie), "Non-crew antags must not be listed at all");
                Assert.That(players, Does.Not.ContainKey(pirate), "Converted crew of off-station antags must not be listed as crew");
                Assert.That(players, Does.Not.ContainKey(ghostRole), "Ghost role antags must not be listed at all");
                Assert.That(players, Does.ContainKey(traitor), "Crew antags must stay listed as plain crew");
                Assert.That(state.Locations.Any(l => l.Points.Any(p => p.Name == "Antag Outpost")), Is.False,
                    "Antag rule grids must not be listed while antags are hidden");
            });

            state = system.BuildState(ghost, admin: true);
            players = state.Players.ToDictionary(p => entMan.GetEntity(p.Entity));

            Assert.Multiple(() =>
            {
                Assert.That(state.ShowAntags, Is.True, "Active admins always get the antag tab");
                Assert.That(players[traitor].IsAntag, Is.True, "Active admins always see crew antags");
                Assert.That(players[nukie].IsAntag, Is.True);
                Assert.That(players, Does.ContainKey(dead), "Active admins always see the dead");
                Assert.That(state.Locations.Any(l => l.Points.Any(p => p.Name == "Antag Outpost")), Is.True,
                    "Active admins always see antag rule grids");
            });
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task GhostsTabListsOnlineGhosts()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true, Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var cfg = server.ResolveDependency<IConfigurationManager>();
        var map = await pair.CreateTestMap();

        EntityUid requester = default, online = default, offline = default;

        await server.WaitPost(() =>
        {
            requester = entMan.SpawnAttachedTo("MobObserver", map.GridCoords);
            online = entMan.SpawnAttachedTo("MobObserver", map.GridCoords);
            offline = entMan.SpawnAttachedTo("MobObserver", map.GridCoords);
            server.PlayerMan.SetAttachedEntity(pair.Player!, online);

            cfg.SetCVar(CCCVars.GhostWarpMenuShowGhosts, true);
            cfg.SetCVar(CCCVars.GhostWarpMenuShowAdminGhosts, false);
        });

        await server.WaitAssertion(() =>
        {
            var system = entMan.System<GhostWarpMenuSystem>();
            var state = system.BuildState(requester);
            var ghosts = state.Ghosts.Select(g => entMan.GetEntity(g.Entity)).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(state.ShowGhosts, Is.True);
                Assert.That(ghosts, Is.EqualTo(new[] { online }), "Only ghosts with a player are listed");
                Assert.That(state.Ghosts.Single().Admin, Is.False);
                Assert.That(state.Players.Select(p => entMan.GetEntity(p.Entity)), Does.Not.Contain(online),
                    "Ghosts are not players of the other tabs");
            });

            // Admin ghosts are the ones able to interact.
            entMan.System<SharedGhostSystem>().SetCanGhostInteract(online, true);
            state = system.BuildState(requester);
            Assert.That(state.Ghosts, Is.Empty, "Admin ghosts are hidden by default");

            state = system.BuildState(requester, admin: true);
            Assert.That(state.Ghosts.Single().Admin, Is.True, "Active admins always see admin ghosts");

            cfg.SetCVar(CCCVars.GhostWarpMenuShowAdminGhosts, true);
            state = system.BuildState(requester);
            Assert.That(state.Ghosts.Single().Admin, Is.True);

            cfg.SetCVar(CCCVars.GhostWarpMenuShowGhosts, false);
            state = system.BuildState(requester);
            Assert.Multiple(() =>
            {
                Assert.That(state.ShowGhosts, Is.False);
                Assert.That(state.Ghosts, Is.Empty, "No ghost may be sent while the ghosts tab is hidden");
            });

            state = system.BuildState(requester, admin: true);
            Assert.That(state.ShowGhosts, Is.True, "Active admins always get the ghosts tab");

            cfg.SetCVar(CCCVars.GhostWarpMenuShowGhosts, true);
            cfg.SetCVar(CCCVars.GhostWarpMenuShowAdminGhosts, false);
        });

        await pair.CleanReturnAsync();
    }
}
