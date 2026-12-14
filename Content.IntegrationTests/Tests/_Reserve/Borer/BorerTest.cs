#nullable enable
using Content.Server._Reserve.Borer;
using Content.Shared._Reserve.Borer;
using Content.Shared.Mind;
using Content.Shared.Body.Systems;
using Content.Shared.Chemistry.Components;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Reserve.Borer;

[TestFixture]
public sealed class BorerTest
{
    [Test]
    public async Task InfestControlRelease()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var minds = server.System<SharedMindSystem>();
        var system = server.System<BorerSystem>();
        await server.WaitAssertion(() =>
        {
            var worm = entities.SpawnEntity("MobSimpleBorer", map.GridCoords);
            var host = entities.SpawnEntity("MobHuman", map.GridCoords);
            var other = entities.SpawnEntity("MobSimpleBorer", map.GridCoords);
            var wormMind = minds.CreateMind(null, "Borer");
            var hostMind = minds.CreateMind(null, "Host");
            minds.TransferTo(wormMind.Owner, worm);
            minds.TransferTo(hostMind.Owner, host);
            Assert.That(system.TryInfest(worm, host), Is.True);
            Assert.That(system.TryInfest(other, host), Is.False);
            var comp = entities.GetComponent<ReserveBorerComponent>(worm);
            Assert.That(comp.Infested, Is.True);
            comp.Points = 300;
            Assert.That(system.TryInject(worm, "Unobtainium"), Is.False);
            Assert.That(comp.Points, Is.EqualTo(300));
            Assert.That(system.TryInject(worm, "Epinephrine"), Is.True);
            Assert.That(comp.Points, Is.EqualTo(270));
            Assert.That(system.TryTakeControl(worm), Is.True);
            Assert.That(comp.Points, Is.EqualTo(20));
            Assert.That(wormMind.Comp.OwnedEntity, Is.EqualTo(host));
            Assert.That(hostMind.Comp.OwnedEntity, Is.EqualTo(worm));
            Assert.That(system.TryLeave(worm), Is.True);
            Assert.That(wormMind.Comp.OwnedEntity, Is.EqualTo(worm));
            Assert.That(hostMind.Comp.OwnedEntity, Is.EqualTo(host));
            Assert.That(comp.Infested, Is.False);
            Assert.That(entities.HasComponent<BorerHostComponent>(host), Is.False);
        });
        await pair.RunTicksSync(5);
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task SugarExpelsBorer()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var system = server.System<BorerSystem>();
        var blood = server.System<SharedBloodstreamSystem>();
        EntityUid worm = default;
        EntityUid host = default;
        await server.WaitAssertion(() =>
        {
            worm = entities.SpawnEntity("MobSimpleBorer", map.GridCoords);
            host = entities.SpawnEntity("MobHuman", map.GridCoords);
            Assert.That(system.TryInfest(worm, host), Is.True);
            var solution = new Solution();
            solution.AddReagent("Sugar", 40);
            Assert.That(blood.TryAddToBloodstream(host, solution), Is.True);
        });
        await pair.RunTicksSync(180);
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.GetComponent<ReserveBorerComponent>(worm).Infested, Is.False);
            Assert.That(entities.HasComponent<BorerHostComponent>(host), Is.False);
        });
        await pair.CleanReturnAsync();
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task DeletionRestoresSurvivingMind(bool deleteHost)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var minds = server.System<SharedMindSystem>();
        var system = server.System<BorerSystem>();
        await server.WaitAssertion(() =>
        {
            var worm = entities.SpawnEntity("MobSimpleBorer", map.GridCoords);
            var host = entities.SpawnEntity("MobHuman", map.GridCoords);
            var wormMind = minds.CreateMind(null, "Borer");
            var hostMind = minds.CreateMind(null, "Host");
            minds.TransferTo(wormMind.Owner, worm);
            minds.TransferTo(hostMind.Owner, host);
            Assert.That(system.TryInfest(worm, host), Is.True);
            entities.GetComponent<ReserveBorerComponent>(worm).Points = 250;
            Assert.That(system.TryTakeControl(worm), Is.True);
            entities.DeleteEntity(deleteHost ? host : worm);
            if (deleteHost)
            {
                Assert.That(entities.EntityExists(worm), Is.True);
                Assert.That(wormMind.Comp.OwnedEntity, Is.EqualTo(worm));
                Assert.That(hostMind.Comp.OwnedEntity, Is.Not.EqualTo(worm));
            }
            else
            {
                Assert.That(hostMind.Comp.OwnedEntity, Is.EqualTo(host));
                Assert.That(entities.HasComponent<BorerHostComponent>(host), Is.False);
                Assert.That(wormMind.Comp.OwnedEntity, Is.Not.EqualTo(host));
            }
        });
        await pair.RunTicksSync(5);
        await pair.CleanReturnAsync();
    }
}
