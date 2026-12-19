// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult.Spells;
using Content.Server.Antag;
using Content.Server.Antag.Components;
using Content.Server.GameTicking;
using Content.Server.Station.Systems;
using Content.Shared.Inventory;
using Content.Shared.Mind;
using Content.Shared.Station.Components;
using Content.Shared.Storage;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._Reserve.BloodCult;

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodCultInitialSelectionTest
{
    [Test]
    public async Task NativeAntagSelectionGivesLeaderAndCultistTheirGear()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true,
            Dirty = true,
            DummyTicker = true,
            InLobby = false,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var cult = server.System<BloodCultSystem>();
        var selection = server.System<AntagSelectionSystem>();
        var ticker = server.System<GameTicker>();
        var stations = server.System<StationSystem>();
        var inventory = server.System<InventorySystem>();
        var sessions = await server.AddBloodCultTestPlayers(3);

        await server.WaitAssertion(() =>
        {
            var station = em.SpawnEntity(null, MapCoordinates.Nullspace);
            em.EnsureComponent<StationDataComponent>(station);
            stations.AddGridToStation(station, map.GridCoords.EntityId);
            Assert.That(ticker.StartGameRule("BloodCult", out var rule), Is.True);
            var antag = em.GetComponent<AntagSelectionComponent>(rule);
            var state = em.GetComponent<BloodCultRuleComponent>(rule);
            Assert.That(antag.Definitions, Has.Count.EqualTo(2));
            var bodies = new EntityUid[3];
            var bags = new EntityUid[3];
            for (var i = 0; i < sessions.Length; i++)
            {
                bodies[i] = em.SpawnEntity("MobHuman", map.GridCoords);
                var mind = minds.CreateMind(sessions[i].UserId, "Initial selection tester");
                minds.TransferTo(mind, bodies[i]);
                bags[i] = em.SpawnEntity("ClothingBackpack", map.GridCoords);
                Assert.That(inventory.TryEquip(bodies[i], bags[i], "back", force: true), Is.True);
            }

            Assert.That(selection.TryMakeAntag((rule, antag), sessions[0], antag.Definitions[0], checkPref: false), Is.True);
            Assert.That(selection.TryMakeAntag((rule, antag), sessions[1], antag.Definitions[1], checkPref: false), Is.True);
            Assert.That(state.CultLeader, Is.EqualTo(bodies[0]));
            Assert.That(em.HasComponent<BloodCultLeaderComponent>(bodies[0]), Is.True);
            Assert.That(em.HasComponent<BloodCultLeaderComponent>(bodies[1]), Is.False);
            Assert.That(state.Cultists, Has.Count.EqualTo(2));
            Assert.That(state.OfferingTarget, Is.EqualTo(bodies[2]));
            Assert.That(antag.AssignedMinds, Has.Count.EqualTo(2));

            for (var i = 0; i < 2; i++)
            {
                Assert.That(cult.IsCultist(bodies[i]), Is.True);
                Assert.That(cult.GetRule(bodies[i])?.Owner, Is.EqualTo(rule));
                Assert.That(em.GetComponent<BloodCultistComponent>(bodies[i]).SpellsMenuAction, Is.Not.Null);
                var mind = minds.GetMind(bodies[i])!.Value;
                Assert.That(em.HasComponent<BloodCultSpellsComponent>(mind), Is.True);
                Assert.That(em.GetComponent<MindComponent>(mind).Objectives, Has.Count.EqualTo(2));
                var contents = em.GetComponent<StorageComponent>(bags[i]).Container.ContainedEntities
                    .Select(uid => em.GetComponent<MetaDataComponent>(uid).EntityPrototype?.ID).ToArray();
                Assert.That(contents, Does.Contain("BloodCultRitualDagger"));
                Assert.That(contents, Does.Contain("RunedMetal20"));
            }
            Assert.That(cult.IsCultist(bodies[2]), Is.False);
        });

        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();
    }
}
