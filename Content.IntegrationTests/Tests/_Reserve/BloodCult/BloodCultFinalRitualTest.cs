// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using System.Linq;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.Constructs;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes.Rending;
using Content.Server._Reserve.BloodCult.Gamerule;
using Content.Server.GameTicking;
using Content.Server.Station.Systems;
using Content.Shared.Mind;
using Content.Shared.Objectives.Systems;
using Content.Shared.Timing;
using Content.Shared.Station.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.BloodCult;

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodCultFinalRitualTest
{
    private static readonly EntProtoId Human = "MobHuman";
    private static readonly ProtoId<BloodRunePrototype> Offering = "CultRuneOffering";
    private static readonly ProtoId<BloodRunePrototype> Rending = "CultRuneDimensionalRending";
    private static readonly EntProtoId Beacon = "DefaultStationBeaconBar";

    [TestCase(false)]
    [TestCase(true)]
    public async Task FinalRitualRequiresInvokersAndTransformsCultists(bool instantFinalAttempt)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true,
            Dirty = true,
            DummyTicker = false,
            InLobby = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var runes = server.System<CultRuneSystem>();
        var cult = server.System<BloodCultSystem>();
        var ticker = server.System<GameTicker>();
        var stations = server.System<StationSystem>();
        var area = server.System<BloodCultAreaSystem>();
        var transform = server.System<SharedTransformSystem>();
        Assert.That(server.ProtoMan.Index<EntityPrototype>(Rending.Id)
            .TryGetComponent<CultRuneComponent>(out var rendingRune, em.ComponentFactory), Is.True);
        var required = rendingRune!.RequiredInvokers;
        // The sacrifice victim, then one cultist short of the ritual, then the last invoker.
        var sessions = await server.AddBloodCultTestPlayers(required + 1);
        EntityUid rule = default;
        EntityUid rune = default;
        EntityUid invoker = default;
        BloodCultRuleComponent state = default!;
        EntityUid? abandonedAudio = null;

        await server.WaitAssertion(() =>
        {
            var station = em.SpawnEntity(null, MapCoordinates.Nullspace);
            em.EnsureComponent<StationDataComponent>(station);
            stations.AddGridToStation(station, map.GridCoords.EntityId);
            em.SpawnEntity(Beacon, map.GridCoords);

            var victim = Spawn(sessions[0]);
            Assert.That(ticker.StartGameRule("BloodCult", out rule), Is.True);
            state = em.GetComponent<BloodCultRuleComponent>(rule);
            Assert.That(state.OfferingTarget, Is.EqualTo(victim));
            Assert.That(state.RitualAreas, Does.Contain(Beacon));
            Assert.That(area.GetArea(map.GridCoords, (rule, state)), Is.EqualTo(Beacon));

            for (var i = 1; i < required; i++)
            {
                var member = Spawn(sessions[i]);
                Assert.That(rules.Convert(rule, member), Is.True);
            }
            invoker = sessions[1].AttachedEntity!.Value;
            var offering = runes.TrySpawnRune(invoker, map.GridCoords, Offering)!.Value;
            Assert.That(runes.InvokeRune((offering, em.GetComponent<CultRuneComponent>(offering)), invoker), Is.Null);
            Assert.That(state.TargetSacrificed, Is.True);
            Assert.That(state.OfferingTarget, Is.Null);
            Assert.That(minds.TryGetMind(invoker, out var mindId, out var mind), Is.True);
            var objective = mind!.Objectives.Single(x => em.GetComponent<MetaDataComponent>(x).EntityPrototype?.ID == "KillTargetCultObjective");
            var info = server.System<SharedObjectivesSystem>().GetInfo(objective, mindId, mind);
            Assert.That(info, Is.Not.Null);
            Assert.That(info!.Value.Progress, Is.EqualTo(1f));
            Assert.That(info.Value.Title, Is.EqualTo(Loc.GetString("objective-sacrifice-title-no-job", ("targetName", "Final ritual tester"))));
            transform.SetCoordinates(sessions[0].AttachedEntity!.Value, map.GridCoords.Offset(new Vector2(6, 0)));
            rune = runes.TrySpawnRune(invoker, map.GridCoords, Rending)!.Value;
            var runeComp = em.GetComponent<CultRuneComponent>(rune);
            Assert.That(state.RitualAreas, Does.Not.Contain(Beacon));
            Assert.That(runes.TrySpawnRune(invoker, map.GridCoords, Rending), Is.Null);
            Assert.That(runes.InvokeRune((rune, runeComp), invoker), Is.Not.Null);
            Assert.That(state.NarSieSummoned, Is.False);

            var last = Spawn(sessions[required]);
            Assert.That(rules.Convert(rule, last), Is.True);
            var abandoned = rune;
            Assert.That(runes.InvokeRune((abandoned, em.GetComponent<CultRuneComponent>(abandoned)), invoker), Is.Null,
                "Failing the headcount must not start a cooldown");
            var parallel = em.SpawnEntity("CultRuneDimensionalRending", map.GridCoords);
            cult.SetCultRule(parallel, rule);
            Assert.That(runes.InvokeRune((parallel, em.GetComponent<CultRuneComponent>(parallel)), invoker),
                Is.EqualTo(Loc.GetString("cult-rending-already-summoning")));
            Assert.That(em.GetComponent<CultRuneRendingComponent>(parallel).Active, Is.False);
            em.DeleteEntity(parallel);
            abandonedAudio = em.GetComponent<CultRuneRendingComponent>(abandoned).AudioEntity;
            Assert.That(abandonedAudio, Is.Not.Null);
            em.DeleteEntity(abandoned);
        });

        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            Assert.That(em.EntityExists(abandonedAudio!.Value), Is.False, "Destroying the rune must stop its global loop");
            Assert.That(state.NarSieSummoned, Is.False);
            var fresh = em.SpawnEntity("CultRuneDimensionalRending", map.GridCoords);
            cult.SetCultRule(fresh, rule);
            rune = fresh;
            var rending = em.GetComponent<CultRuneRendingComponent>(rune);
            rending.SummonTime = TimeSpan.FromSeconds(2);
            server.System<UseDelaySystem>().SetLength(rune, TimeSpan.FromSeconds(0.1));
            Assert.That(runes.InvokeRune((rune, em.GetComponent<CultRuneComponent>(rune)), invoker), Is.Null);
            Assert.That(rending.Active, Is.True);
            transform.SetCoordinates(invoker, map.GridCoords.Offset(new Vector2(6, 0)));
        });

        await pair.RunTicksSync(15);
        await server.WaitAssertion(() =>
        {
            Assert.That(state.NarSieSummoned, Is.False);
            var rending = em.GetComponent<CultRuneRendingComponent>(rune);
            Assert.That(rending.Active, Is.False, "The lead invoker must not leave the rune during the ritual");
            Assert.That(rending.AudioEntity, Is.Null);
            transform.SetCoordinates(invoker, map.GridCoords);
            rending.SummonTime = instantFinalAttempt ? TimeSpan.Zero : TimeSpan.FromSeconds(0.1);
            Assert.That(runes.InvokeRune((rune, em.GetComponent<CultRuneComponent>(rune)), invoker), Is.Null);
            if (instantFinalAttempt)
            {
                Assert.That(state.NarSieSummoned, Is.True);
                Assert.That(rending.Active, Is.False);
                Assert.That(rending.AudioEntity, Is.Null);
            }
            else
            {
                for (var i = 2; i <= required; i++)
                    transform.SetCoordinates(sessions[i].AttachedEntity!.Value, map.GridCoords.Offset(new Vector2(6, 0)));
                Assert.That(runes.CanCompleteRune(rune, invoker), Is.True,
                    "The other invokers can leave to defend the area once the ritual has begun");
            }
        });

        await pair.RunTicksSync(15);
        await server.WaitAssertion(() =>
        {
            Assert.That(state.NarSieSummoned, Is.True);
            Assert.That(state.WinCondition, Is.EqualTo(CultWinCondition.Win));
            Assert.That(state.Cultists, Is.Empty);
            for (var i = 1; i <= required; i++)
            {
                var harvester = sessions[i].AttachedEntity!.Value;
                Assert.That(em.GetComponent<MetaDataComponent>(harvester).EntityPrototype?.ID, Is.EqualTo("ConstructHarvester"));
                Assert.That(em.HasComponent<ConstructComponent>(harvester), Is.True);
                Assert.That(cult.GetRule(harvester)?.Owner, Is.EqualTo(rule));
            }
        });
        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();

        EntityUid Spawn(ICommonSession session)
        {
            var mob = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.CreateMind(session.UserId, "Final ritual tester"), mob);
            return mob;
        }
    }
}
