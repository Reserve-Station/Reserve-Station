#nullable enable
using System.Numerics;
using Content.Server._Reserve.Borer;
using Content.Server.Gravity;
using Content.Server.Ghost.Roles.Components;
using Content.Shared.Ghost.Roles.Components;
using Content.Shared._Reserve.Borer;
using Content.Shared.Mind;
using Content.Shared.Actions;
using Content.Shared.Body.Components;
using Content.Shared.Chemistry.EntitySystems;
using System.Linq;
using Robust.Server.GameObjects;
using Content.Shared.Body.Systems;
using Content.Shared.Chemistry.Components;
using Content.Shared.Stunnable;
using Content.Shared.Gravity;
using Robust.Shared.GameObjects;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._Reserve.Borer;

[TestFixture]
public sealed class BorerTest
{
    [Test]
    public async Task NativePrototypesProvideGhostSpawnAndBorerActions()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;

        await server.WaitAssertion(() =>
        {
            var marker = entities.SpawnEntity("SpawnPointGhostBorer", map.GridCoords);
            var spawner = entities.GetComponent<GhostRoleMobSpawnerComponent>(marker);
            Assert.That(spawner.Prototype?.Id, Is.EqualTo("MobSimpleBorer"));

            var worm = entities.SpawnEntity("MobSimpleBorer", map.GridCoords);
            Assert.That(entities.HasComponent<GhostRoleComponent>(worm), Is.True);
            var behavior = entities.GetComponent<ReserveBorerComponent>(worm);
            Assert.That(behavior.ParalyzeSeconds, Is.LessThan(behavior.InfestSeconds));

            var link = entities.GetComponent<BorerLinkComponent>(worm);
            var actionIds = link.WormActions
                .Select(action => entities.GetComponent<MetaDataComponent>(action).EntityPrototype?.ID);
            Assert.That(actionIds, Is.EquivalentTo(new[] { "ActionBorerInfest", "ActionBorerStunVictim" }));
        });

        await pair.RunTicksSync(5);
        await pair.CleanReturnAsync();
    }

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

    [TestCase(true)]
    [TestCase(false)]
    public async Task HostCanEscapeAfterParalysis(bool gravityEnabled)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var transform = server.System<SharedTransformSystem>();
        var timing = server.ResolveDependency<IGameTiming>();
        EntityUid worm = default;
        EntityUid host = default;
        await server.WaitAssertion(() =>
        {
            if (gravityEnabled)
            {
                var gravity = entities.EnsureComponent<GravityComponent>(map.Grid);
                server.System<GravitySystem>().EnableGravity(map.Grid, gravity);
            }

            worm = entities.SpawnEntity("MobSimpleBorer", map.GridCoords.Offset(new Vector2(0.15f, 0.5f)));
            host = entities.SpawnEntity("MobHuman", map.GridCoords.Offset(new Vector2(0.85f, 0.5f)));
            var stun = new BorerStunActionEvent { Target = host };
            entities.EventBus.RaiseLocalEvent(worm, stun, true);
            Assert.That(stun.Handled, Is.True);
            Assert.That(entities.HasComponent<StunnedComponent>(host), Is.EqualTo(gravityEnabled));

            var infest = new BorerInfestActionEvent { Target = host };
            entities.EventBus.RaiseLocalEvent(worm, infest, true);
            Assert.That(infest.Handled, Is.True);
        });
        await pair.RunTicksSync(4 * timing.TickRate);
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.HasComponent<StunnedComponent>(host), Is.False);
            Assert.That(entities.HasComponent<BorerHostComponent>(host), Is.False);
            transform.SetCoordinates(host, map.GridCoords.Offset(new Vector2(6, 0)));
        });
        await pair.RunTicksSync(2 * timing.TickRate);
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.GetComponent<ReserveBorerComponent>(worm).Infested, Is.False);
            Assert.That(entities.HasComponent<BorerHostComponent>(host), Is.False);
        });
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

    [Test]
    public async Task PossessedHostCanInjectButVictimCannot()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true, DummyTicker = false });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var minds = server.System<SharedMindSystem>();
        var system = server.System<BorerSystem>();
        var actions = server.System<SharedActionsSystem>();
        var ui = server.System<UserInterfaceSystem>();
        var solutions = server.System<SharedSolutionContainerSystem>();
        EntityUid worm = default;
        EntityUid host = default;
        await server.WaitAssertion(() =>
        {
            worm = entities.SpawnEntity("MobSimpleBorer", map.GridCoords);
            host = entities.SpawnEntity("MobHuman", map.GridCoords);
            var wormMind = minds.CreateMind(pair.Player!.UserId, "Borer");
            var hostMind = minds.CreateMind(null, "Host");
            minds.TransferTo(wormMind.Owner, worm);
            minds.TransferTo(hostMind.Owner, host);
            Assert.That(system.TryInfest(worm, host), Is.True);
            var comp = entities.GetComponent<ReserveBorerComponent>(worm);
            comp.Points = 350;
            Assert.That(system.TryTakeControl(worm), Is.True);
            Assert.That(comp.Points, Is.EqualTo(100));
            Assert.That(wormMind.Comp.OwnedEntity, Is.EqualTo(host));
            Assert.That(hostMind.Comp.OwnedEntity, Is.EqualTo(worm));
            Assert.That(actions.GetActions(host).Any(a => entities.GetComponent<MetaDataComponent>(a.Owner).EntityPrototype?.ID == "ActionBorerInjectWindowOpen"), Is.True);
            Assert.That(actions.GetActions(worm).Any(a => entities.GetComponent<MetaDataComponent>(a.Owner).EntityPrototype?.ID == "ActionBorerInjectWindowOpen"), Is.False);
            Assert.That(system.TryInject(worm, "Epinephrine"), Is.False);
            Assert.That(system.TryInject(host, "Unobtainium"), Is.False);

            var ev = new BorerInjectMenuActionEvent();
            entities.EventBus.RaiseLocalEvent(host, ev, true);
            Assert.That(ev.Handled, Is.True);
            Assert.That(ui.IsUiOpen(host, BorerUiKey.Key, host), Is.True);
            Assert.That(ui.TryGetUiState<BorerUiState>(host, BorerUiKey.Key, out var menu), Is.True);
            Assert.That(menu!.Points, Is.EqualTo(100));
            // A message from the displaced owner cannot spend the worm's resources.
            entities.EventBus.RaiseLocalEvent(host, new BorerInjectMessage("Epinephrine")
                { Actor = worm, UiKey = BorerUiKey.Key }, true);
            Assert.That(comp.Points, Is.EqualTo(100));
            ui.RaiseUiMessage(host, BorerUiKey.Key, new BorerInjectMessage("Epinephrine") { Actor = host });
            Assert.That(comp.Points, Is.EqualTo(70));
            Assert.That(solutions.TryGetSolution(host, BloodstreamComponent.DefaultBloodSolutionName, out _, out var blood), Is.True);
            Assert.That(blood!.Contents.Any(r => r.Reagent.Prototype == "Epinephrine" && r.Quantity == 10), Is.True);
            Assert.That(ui.TryGetUiState<BorerUiState>(host, BorerUiKey.Key, out menu), Is.True);
            Assert.That(menu!.Points, Is.EqualTo(70));
        });
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            var comp = entities.GetComponent<ReserveBorerComponent>(worm);
            var link = entities.GetComponent<BorerLinkComponent>(worm);
            system.RestoreControl(worm, comp, link);
            Assert.That(ui.IsUiOpen(host, BorerUiKey.Key, host), Is.False);
            Assert.That(ui.TryGetUiState<BorerUiState>(host, BorerUiKey.Key, out _), Is.False);
            Assert.That(actions.GetActions(host).Any(a => entities.GetComponent<MetaDataComponent>(a.Owner).EntityPrototype?.ID == "ActionBorerInjectWindowOpen"), Is.False);
            var points = comp.Points;
            Assert.That(system.TryInject(host, "Epinephrine"), Is.False);
            Assert.That(comp.Points, Is.EqualTo(points));
            Assert.That(system.TryInject(worm, "Epinephrine"), Is.True);
            Assert.That(comp.Points, Is.EqualTo(points - 30));
        });
        await pair.RunTicksSync(5);
        await pair.CleanReturnAsync();
    }
}
