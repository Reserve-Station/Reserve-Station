// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server.Body.Systems;
using Content.Shared.Body.Components;
using Content.Shared.Body.Part;
using Content.Shared.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Silicons.Borgs.Components;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Reserve.IPC;

public sealed class IPCBrainGibTest
{
    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public async Task IpcGibPreservesOccupiedBrain(bool gibOrgans, bool dead)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await pair.CreateTestMap();
        var body = server.System<BodySystem>();
        var minds = server.System<SharedMindSystem>();
        EntityUid ipc = default;
        EntityUid brain = default;
        EntityUid mind = default;

        await server.WaitAssertion(() =>
        {
            ipc = entities.SpawnAtPosition("MobIPC", map.GridCoords);
            Assert.That(body.TryGetBodyOrganEntityComps<BorgBrainComponent>(ipc, out var brains), Is.True);
            brain = brains!.Single().Owner;
            mind = minds.CreateMind(null, "IPC gib tester").Owner;
            minds.TransferTo(mind, ipc);
            if (dead)
                server.System<MobStateSystem>().ChangeMobState(ipc, MobState.Dead);
            body.GibBody(ipc, gibOrgans: gibOrgans);
        });

        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.EntityExists(ipc), Is.False);
            Assert.That(entities.EntityExists(brain), Is.True);
            Assert.That(minds.TryGetMind(brain, out var actualMind, out _), Is.True);
            Assert.That(actualMind, Is.EqualTo(mind));

            var target = entities.SpawnAtPosition("MobIPC", map.GridCoords);
            Assert.That(body.TryGetBodyOrganEntityComps<BorgBrainComponent>(target, out var existing), Is.True);
            Assert.That(body.RemoveOrgan(existing!.Single().Owner), Is.True);
            var chest = body.GetBodyChildrenOfType(target, BodyPartType.Chest).Single().Id;
            Assert.That(body.InsertOrgan(chest, brain, "posbrain"), Is.True);
            Assert.That(minds.TryGetMind(target, out actualMind, out _), Is.True);
            Assert.That(actualMind, Is.EqualTo(mind));
        });

        await pair.CleanReturnAsync();
    }
}
