// SPDX-License-Identifier: AGPL-3.0-or-later
using System.Numerics;
using System.Linq;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes;
using Content.Server._Reserve.BloodCult.Gamerule;
using Content.Server.GameTicking;
using Content.Server.Station.Systems;
using Content.Shared.Mind;
using Content.Shared.Objectives.Systems;
using Content.Shared.Station.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.BloodCult;

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodCultAreaAndTargetTest
{
    private static readonly EntProtoId Bar = "DefaultStationBeaconBar";
    private static readonly EntProtoId Medical = "DefaultStationBeaconMedical";
    private static readonly EntProtoId Human = "MobHuman";
    private static readonly ProtoId<BloodRunePrototype> Rending = "CultRuneDimensionalRending";

    [Test]
    public async Task ConsumedAreaDoesNotMaskAvailableOverlap()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, InLobby = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var area = server.System<BloodCultAreaSystem>();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var runes = server.System<CultRuneSystem>();

        await server.WaitAssertion(() =>
        {
            var station = em.SpawnEntity(null, MapCoordinates.Nullspace);
            em.EnsureComponent<StationDataComponent>(station);
            server.System<StationSystem>().AddGridToStation(station, map.Grid.Owner);
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var state = em.GetComponent<BloodCultRuleComponent>(rule);
            state.Station = station;
            state.TargetSacrificed = true;
            var center = map.GridCoords;
            state.RitualAreas.AddRange([Bar, Medical]);
            state.RitualAreaPositions[Bar] = em.GetNetCoordinates(center);
            state.RitualAreaPositions[Medical] = em.GetNetCoordinates(center.Offset(new Vector2(3, 0)));
            var mob = em.SpawnEntity(Human, center);
            minds.TransferTo(minds.CreateMind(null, "Ritual test"), mob);
            Assert.That(rules.Convert(rule, mob), Is.True);

            Assert.That(area.GetArea(center, (rule, state)), Is.EqualTo(Bar));
            Assert.That(runes.TrySpawnRune(mob, center, Rending), Is.Not.Null);
            Assert.That(state.RitualAreas, Is.EquivalentTo(new[] { Medical }));
            Assert.That(area.GetArea(center, (rule, state)), Is.EqualTo(Medical));
            // The second rune is on a different tile, but within both original circles.
            Assert.That(runes.TrySpawnRune(mob, center.Offset(new Vector2(2, 0)), Rending), Is.Not.Null);
            Assert.That(state.RitualAreas, Is.Empty);
            Assert.That(area.GetArea(center, (rule, state)), Is.Null);
            Assert.That(runes.TrySpawnRune(mob, center, Rending), Is.Null);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task StationWithoutBeaconsHasOneEmergencyRitualSite()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, InLobby = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var area = server.System<BloodCultAreaSystem>();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var runes = server.System<CultRuneSystem>();
        await server.WaitAssertion(() =>
        {
            var station = em.SpawnEntity(null, MapCoordinates.Nullspace);
            em.EnsureComponent<StationDataComponent>(station);
            server.System<StationSystem>().AddGridToStation(station, map.Grid.Owner);
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var state = em.GetComponent<BloodCultRuleComponent>(rule);
            state.Station = station;
            state.TargetSacrificed = true;
            area.SelectAreas((rule, state));
            Assert.That(state.RitualAreas, Is.EquivalentTo(new[] { BloodCultAreaSystem.FallbackArea }));
            Assert.That(state.RitualAreaPositions, Is.Empty);
            Assert.That(area.GetArea(map.GridCoords, (rule, state)), Is.EqualTo(BloodCultAreaSystem.FallbackArea));
            Assert.That(area.GetArea(map.GridCoords.Offset(new Vector2(100, 100)), (rule, state)), Is.Null);
            var maps = server.System<SharedMapSystem>();
            var other = maps.CreateGridEntity(map.MapId);
            maps.SetTile(other.Owner, other.Comp, Vector2i.Zero, map.Tile.Tile);
            Assert.That(area.GetArea(new EntityCoordinates(other, 0.5f, 0.5f), (rule, state)), Is.Null);
            var member = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.CreateMind(null, "Fallback tester"), member);
            Assert.That(rules.Convert(rule, member), Is.True);
            Assert.That(runes.TrySpawnRune(member, map.GridCoords, Rending), Is.Not.Null);
            Assert.That(state.RitualAreas, Is.Empty);
            Assert.That(area.GetArea(map.GridCoords, (rule, state)), Is.Null);
            Assert.That(runes.TrySpawnRune(member, map.GridCoords, Rending), Is.Null);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task SacrificeExileUsesContinuousTimeAwayFromStation()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, InLobby = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var maps = server.System<SharedMapSystem>();
        var transform = server.System<SharedTransformSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var minds = server.System<SharedMindSystem>();
        var sessions = await server.AddBloodCultTestPlayers(2);
        EntityUid target = default, replacement = default;
        EntityCoordinates offStationA = default, offStationB = default;
        BloodCultRuleComponent state = default!;
        BloodCultTargetComponent marker = default!;
        TimeSpan? firstDeadline = null;

        await server.WaitAssertion(() =>
        {
            var station = em.SpawnEntity(null, MapCoordinates.Nullspace);
            em.EnsureComponent<StationDataComponent>(station);
            server.System<StationSystem>().AddGridToStation(station, map.Grid.Owner);
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            state = em.GetComponent<BloodCultRuleComponent>(rule);
            state.Station = station;
            target = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.CreateMind(sessions[0].UserId, "Exiled sacrifice"), target);
            replacement = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.CreateMind(sessions[1].UserId, "Replacement sacrifice"), replacement);
            rules.SetOfferingTarget((rule, state), target);
            marker = em.GetComponent<BloodCultTargetComponent>(target);
            marker.ExileTime = TimeSpan.FromSeconds(8);
            offStationA = CreateAwayGrid(20);
            offStationB = CreateAwayGrid(30);
            transform.SetCoordinates(target, offStationA);

            EntityCoordinates CreateAwayGrid(float offset)
            {
                var grid = maps.CreateGridEntity(map.MapId);
                transform.SetCoordinates(grid.Owner, new EntityCoordinates(map.MapUid, offset, 0));
                maps.SetTile(grid.Owner, grid.Comp, Vector2i.Zero, map.Tile.Tile);
                return new EntityCoordinates(grid.Owner, 0.5f, 0.5f);
            }
        });
        await pair.RunTicksSync(75);
        await server.WaitAssertion(() =>
        {
            firstDeadline = marker.NextExiled;
            Assert.That(firstDeadline, Is.Not.Null, "Leaving the station starts the exile countdown");
            transform.SetCoordinates(target, offStationB);
        });
        await pair.RunTicksSync(75);
        await server.WaitAssertion(() =>
        {
            Assert.That(marker.NextExiled, Is.EqualTo(firstDeadline), "Changing off-station grids must not reset the countdown");
            transform.SetCoordinates(target, map.GridCoords);
        });
        await pair.RunTicksSync(75);
        await server.WaitAssertion(() =>
        {
            Assert.That(marker.NextExiled, Is.Null, "Returning to the station cancels the countdown");
            Assert.That(state.OfferingTarget, Is.EqualTo(target));
            transform.SetCoordinates(target, offStationA);
        });
        await pair.RunTicksSync(660);
        await server.WaitAssertion(() =>
        {
            Assert.That(state.OfferingTarget, Is.EqualTo(replacement));
            Assert.That(em.HasComponent<BloodCultTargetComponent>(target), Is.False);
        });
        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task RivalConversionReassignsTheOtherCultsSacrifice()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, InLobby = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var sessions = await server.AddBloodCultTestPlayers(2);
        EntityUid previous = default;
        NetEntity netRule = default, netReplacement = default;

        await server.WaitAssertion(() =>
        {
            var station = em.SpawnEntity(null, MapCoordinates.Nullspace);
            em.EnsureComponent<StationDataComponent>(station);
            server.System<StationSystem>().AddGridToStation(station, map.Grid.Owner);
            previous = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.CreateMind(sessions[0].UserId, "Original sacrifice"), previous);
            Assert.That(server.System<GameTicker>().StartGameRule("BloodCult", out var rule), Is.True);
            var state = em.GetComponent<BloodCultRuleComponent>(rule);
            Assert.That(state.OfferingTarget, Is.EqualTo(previous));

            var member = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.GetOrCreateMind(pair.Player!.UserId), member);
            Assert.That(rules.Convert(rule, member), Is.True);
            var replacement = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.CreateMind(sessions[1].UserId, "Replacement sacrifice"), replacement);

            var rival = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            Assert.That(rules.Convert(rival, previous), Is.True);
            Assert.That(state.OfferingTarget, Is.EqualTo(replacement));
            Assert.That(state.TargetSacrificed, Is.False);
            Assert.That(em.GetComponent<BloodCultTargetComponent>(replacement).Rule, Is.EqualTo(rule));
            Assert.That(minds.TryGetMind(member, out var mindId, out var mind), Is.True);
            var objective = mind!.Objectives.Single(x => em.GetComponent<MetaDataComponent>(x).EntityPrototype?.ID == "KillTargetCultObjective");
            var info = server.System<SharedObjectivesSystem>().GetInfo(objective, mindId, mind);
            Assert.That(info, Is.Not.Null);
            Assert.That(info!.Value.Title, Is.EqualTo(Loc.GetString("objective-sacrifice-title-no-job",
                ("targetName", "Replacement sacrifice"))));
            Assert.That(info.Value.Progress, Is.Zero);

            netRule = em.GetNetEntity(rule);
            netReplacement = em.GetNetEntity(replacement);
        });
        await pair.RunTicksSync(15);
        await server.WaitAssertion(() => Assert.That(em.HasComponent<BloodCultTargetComponent>(previous), Is.False));
        var client = pair.Client;
        await client.WaitAssertion(() =>
        {
            var clientRule = client.EntMan.GetEntity(netRule);
            var state = client.EntMan.GetComponent<BloodCultRuleComponent>(clientRule);
            Assert.That(client.EntMan.GetNetEntity(state.OfferingTarget!.Value), Is.EqualTo(netReplacement));
        });

        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task DisappearingSacrificeUpdatesConnectedClientAndClearsWhenNoTargetRemains()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, InLobby = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var sessions = await server.AddBloodCultTestPlayers(2);
        EntityUid rule = default, first = default, second = default, member = default;
        NetEntity netRule = default, netFirst = default, netSecond = default;

        await server.WaitAssertion(() =>
        {
            var station = em.SpawnEntity(null, MapCoordinates.Nullspace);
            em.EnsureComponent<StationDataComponent>(station);
            server.System<StationSystem>().AddGridToStation(station, map.Grid.Owner);
            first = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.CreateMind(sessions[0].UserId, "First target"), first);
            Assert.That(server.System<GameTicker>().StartGameRule("BloodCult", out rule), Is.True);
            Assert.That(em.GetComponent<BloodCultRuleComponent>(rule).OfferingTarget, Is.EqualTo(first));
            member = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.GetOrCreateMind(pair.Player!.UserId), member);
            Assert.That(rules.Convert(rule, member), Is.True);
            second = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.CreateMind(sessions[1].UserId, "Second target"), second);
            CheckObjective("First target");
            netRule = em.GetNetEntity(rule);
            netFirst = em.GetNetEntity(first);
            netSecond = em.GetNetEntity(second);
        });
        await pair.RunTicksSync(15);
        await CheckClient(netFirst);

        await server.WaitAssertion(() =>
        {
            em.DeleteEntity(first);
            Assert.That(em.GetComponent<BloodCultRuleComponent>(rule).OfferingTarget, Is.EqualTo(second));
            CheckObjective("Second target");
        });
        await pair.RunTicksSync(15);
        await CheckClient(netSecond);

        await server.WaitAssertion(() =>
        {
            em.DeleteEntity(second);
            var state = em.GetComponent<BloodCultRuleComponent>(rule);
            Assert.That(state.OfferingTarget, Is.Null);
            Assert.That(state.TargetSacrificed, Is.False);
            CheckObjective(null);
        });
        await pair.RunTicksSync(15);
        await CheckClient(null);

        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();

        void CheckObjective(string? name)
        {
            Assert.That(minds.TryGetMind(member, out var mindId, out var mind), Is.True);
            var objective = mind!.Objectives.Single(x => em.GetComponent<MetaDataComponent>(x).EntityPrototype?.ID == "KillTargetCultObjective");
            var info = server.System<SharedObjectivesSystem>().GetInfo(objective, mindId, mind);
            Assert.That(info, Is.Not.Null);
            var title = name == null
                ? Loc.GetString("objective-sacrifice-pending")
                : Loc.GetString("objective-sacrifice-title-no-job", ("targetName", name));
            Assert.That(info!.Value.Title, Is.EqualTo(title));
            Assert.That(info.Value.Progress, Is.Zero);
        }

        async Task CheckClient(NetEntity? expected)
        {
            await pair.Client.WaitAssertion(() =>
            {
                var client = pair.Client.EntMan;
                var state = client.GetComponent<BloodCultRuleComponent>(client.GetEntity(netRule));
                Assert.That(client.GetNetEntity(state.OfferingTarget), Is.EqualTo(expected));
            });
        }
    }
}
