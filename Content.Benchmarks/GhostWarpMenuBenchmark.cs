// SPDX-License-Identifier: AGPL-3.0-or-later

#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using Content.Client._Reserve.Ghost.Warps;
using Content.Client.UserInterface.Systems.Ghost.Controls;
using Content.IntegrationTests;
using Content.IntegrationTests.Pair;
using Content.Server._Reserve.Ghost.Warps;
using Content.Server.Ghost;
using Content.Server.Mind;
using Content.Server.Roles;
using Content.Shared._Reserve.Ghost.Warps;
using Content.Shared.Ghost;
using Content.Shared.Warps;
using Robust.Shared;
using Robust.Shared.Analyzers;
using Robust.Shared.EntitySerialization;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.IoC;
using Robust.Shared.Map;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Robust.UnitTesting.Pool;

namespace Content.Benchmarks;

/// <summary>
/// Compares the upstream ghost warp list with the Reserve tabbed warp menu,
/// on the server (building the response) and on the client (building the window controls).
/// </summary>
[Virtual]
[MemoryDiagnoser]
public class GhostWarpMenuBenchmark
{
    public const string Map = "Maps/exo.yml";

    private static readonly string[] Jobs =
    [
        "Passenger", "StationEngineer", "SecurityOfficer", "MedicalDoctor", "Scientist",
        "CargoTechnician", "Botanist", "Captain", "ChiefEngineer", "Borg",
    ];

    [Params(10, 25, 40)]
    public int PlayerCount { get; set; }

    private TestPair _pair = default!;
    private EntityUid _ghost;

    private Func<EntityUid, IEnumerable<GhostWarp>> _upstreamPlayers = default!;
    private Func<IEnumerable<GhostWarp>> _upstreamLocations = default!;
    private GhostWarpMenuSystem _reserve = default!;

    private List<GhostWarp> _upstreamState = default!;
    private GhostWarpMenuStateEvent _reserveState = default!;
    private GhostTargetWindow _upstreamWindow = default!;
    private GhostWarpMenuWindow _reserveWindow = default!;

    [GlobalSetup]
    public void Setup()
    {
#if !DEBUG
        ProgramShared.PathOffset = "../../../../";
#endif
        PoolManager.Startup();
        _pair = PoolManager.GetServerClient(testContext: new ExternalTestContext("Benchmark", StreamWriter.Null))
            .GetAwaiter()
            .GetResult();

        SetupAsync().Wait();
        BindServerIoC();

        _upstreamState = Server_Upstream();
        _reserveState = Server_Reserve();

        var serializer = _pair.Server.ResolveDependency<IRobustSerializer>();
        Console.WriteLine($"[GhostWarpMenu] players={PlayerCount} " +
                          $"upstream payload={Measure(serializer, new GhostWarpsResponseEvent(_upstreamState))} B ({_upstreamState.Count} entries), " +
                          $"reserve payload={Measure(serializer, _reserveState)} B " +
                          $"({_reserveState.Players.Count} players, {_reserveState.Locations.Sum(l => l.Points.Count)} points)");
    }

    private void BindServerIoC()
    {
        // Server benchmarks run on this thread, not the server's, so they need its IoC context.
        IoCManager.InitThread(_pair.Server.InstanceDependencyCollection, replaceExisting: true);
    }

    private async Task SetupAsync()
    {
        var server = _pair.Server;
        var entMan = server.EntMan;

        await server.WaitPost(() =>
        {
            var opts = DeserializationOptions.Default with { InitializeMaps = true };
            if (!entMan.System<MapLoaderSystem>().TryLoadMap(new ResPath(Map), out _, out _, opts))
                throw new Exception("Map load failed");
        });

        var spawns = entMan.AllComponentsList<WarpPointComponent>()
            .Select(x => entMan.GetComponent<TransformComponent>(x.Uid).Coordinates)
            .ToArray();

        var players = await server.AddDummySessions(PlayerCount + 1);
        await server.WaitPost(() =>
        {
            var minds = server.System<MindSystem>();
            var roles = server.System<RoleSystem>();

            for (var i = 0; i < PlayerCount; i++)
            {
                var uid = entMan.SpawnAttachedTo("MobHuman", spawns[i % spawns.Length]);
                minds.ControlMob(players[i].UserId, uid);
                var mind = minds.GetMind(uid)!.Value;

                // Roughly a round: 80% crew, every 10th a traitor, 15% ghost roles, the rest non-crew antags.
                var roll = i % 20;
                if (roll < 16)
                    roles.MindAddJobRole(mind, silent: true, jobPrototype: Jobs[i % Jobs.Length]);
                if (roll is 0 or 10)
                    roles.MindAddRole(mind, "MindRoleTraitor", silent: true);
                if (roll is 16 or 17 or 18)
                    roles.MindAddRole(mind, "MindRoleGhostRoleNeutral", silent: true);
                if (roll == 19)
                    roles.MindAddRole(mind, "MindRoleNukeops", silent: true);
            }

            _ghost = entMan.SpawnAttachedTo("MobObserver", spawns[0]);
            minds.ControlMob(players[PlayerCount].UserId, _ghost);
        });

        var ghostSystem = server.System<GhostSystem>();
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        _upstreamPlayers = typeof(GhostSystem).GetMethod("GetPlayerWarps", flags)!
            .CreateDelegate<Func<EntityUid, IEnumerable<GhostWarp>>>(ghostSystem);
        _upstreamLocations = typeof(GhostSystem).GetMethod("GetLocationWarps", flags)!
            .CreateDelegate<Func<IEnumerable<GhostWarp>>>(ghostSystem);
        _reserve = server.System<GhostWarpMenuSystem>();

        await _pair.Client.WaitPost(() =>
        {
            _upstreamWindow = new GhostTargetWindow();
            _reserveWindow = new GhostWarpMenuWindow();
        });
    }

    private static long Measure(IRobustSerializer serializer, object message)
    {
        using var stream = new MemoryStream();
        serializer.Serialize(stream, message);
        return stream.Length;
    }

    [GlobalCleanup]
    public async Task Cleanup()
    {
        await _pair.DisposeAsync();
        PoolManager.Shutdown();
    }

    [Benchmark]
    public List<GhostWarp> Server_Upstream()
    {
        return _upstreamPlayers(_ghost).Concat(_upstreamLocations()).ToList();
    }

    [Benchmark]
    public GhostWarpMenuStateEvent Server_Reserve()
    {
        return _reserve.BuildState(_ghost);
    }

    /// <summary>
    /// Cost of a client WaitPost with no work, to subtract from the client benchmarks.
    /// </summary>
    [Benchmark]
    public void Client_Baseline()
    {
        _pair.Client.WaitPost(() => { }).Wait();
    }

    [Benchmark]
    public void Client_Upstream()
    {
        _pair.Client.WaitPost(() =>
        {
            _upstreamWindow.UpdateWarps(_upstreamState);
            _upstreamWindow.Populate();
        }).Wait();
    }

    [Benchmark]
    public void Client_Reserve()
    {
        _pair.Client.WaitPost(() => _reserveWindow.UpdateState(_reserveState)).Wait();
    }
}
