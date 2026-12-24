// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Goobstation.Server._Reserve.CorticalBorer;
using Content.Goobstation.Shared._Reserve.CorticalBorer;
using Content.Goobstation.Shared._Reserve.CorticalBorer.Components;
using Content.Server.Ghost;
using Content.Server.Ghost.Roles.Components;
using Content.Shared.Actions;
using Content.Shared.Body.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Ghost;
using Content.Shared.Ghost.Roles.Components;
using Content.Shared.MedicalScanner;
using Content.Shared.Mind;
using Robust.Server.GameObjects;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Borer;

[TestFixture]
public sealed class CorticalBorerTest
{
    [Test]
    public async Task GoobPrototypeAndChemistry()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var ents = server.EntMan;
        var system = server.System<CorticalBorerSystem>();
        var proto = server.ResolveDependency<IPrototypeManager>();
        var solutions = server.System<SharedSolutionContainerSystem>();
        await server.WaitAssertion(() =>
        {
            var worm = ents.SpawnEntity("MobCorticalBorer", map.GridCoords);
            var host = ents.SpawnEntity("MobHuman", map.GridCoords);
            var marker = ents.SpawnEntity("SpawnPointGhostCorticalBorer", map.GridCoords);
            Assert.That(ents.GetComponent<GhostRoleMobSpawnerComponent>(marker).Prototype?.Id,
                Is.EqualTo("MobCorticalBorer"));
            var comp = ents.GetComponent<CorticalBorerComponent>(worm);
            var borer = new Entity<CorticalBorerComponent>(worm, comp);
            Assert.That(comp.ChemicalPointCap, Is.EqualTo(250));
            system.InfestTarget(borer, host);
            Assert.That(comp.Host, Is.EqualTo(host));
            Assert.That(ents.GetComponent<CorticalBorerInfestedComponent>(host).InfestationContainer.Contains(worm), Is.True);
            system.UpdateChems(borer, 500);
            Assert.That(comp.ChemicalPoints, Is.EqualTo(250));
            var chem = proto.Index<CorticalBorerChemicalPrototype>("borerEpinephrine");
            Assert.That(system.TryInjectHost(borer, chem, -10), Is.False);
            Assert.That(system.TryInjectHost(borer, chem, 100), Is.False);
            Assert.That(comp.ChemicalPoints, Is.EqualTo(250));
            Assert.That(system.TryInjectHost(borer, chem, 5), Is.True);
            Assert.That(comp.ChemicalPoints, Is.EqualTo(200));
            Assert.That(solutions.TryGetSolution(host, BloodstreamComponent.DefaultBloodSolutionName, out _, out var blood), Is.True);
            Assert.That(blood!.Contents.Any(r => r.Reagent.Prototype == "Epinephrine" && r.Quantity == 5), Is.True);
            Assert.That(system.TryEjectBorer(borer), Is.True);
            Assert.That(comp.Host, Is.Null);
        });
        await pair.RunTicksSync(3);
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task PossessionRestoresMindsAndMenus()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true, DummyTicker = false });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var ents = server.EntMan;
        var minds = server.System<SharedMindSystem>();
        var system = server.System<CorticalBorerSystem>();
        var actions = server.System<SharedActionsSystem>();
        var ui = server.System<UserInterfaceSystem>();
        await server.WaitAssertion(() =>
        {
            var worm = ents.SpawnEntity("MobCorticalBorer", map.GridCoords);
            var host = ents.SpawnEntity("MobHuman", map.GridCoords);
            var wormMind = minds.CreateMind(pair.Player!.UserId, "Borer");
            var hostMind = minds.CreateMind(null, "Host");
            minds.TransferTo(wormMind.Owner, worm);
            minds.TransferTo(hostMind.Owner, host);
            var borer = new Entity<CorticalBorerComponent>(worm, ents.GetComponent<CorticalBorerComponent>(worm));
            system.InfestTarget(borer, host);
            var infested = ents.GetComponent<CorticalBorerInfestedComponent>(host);
            system.TakeControlHost(borer, infested);
            Assert.That(wormMind.Comp.OwnedEntity, Is.EqualTo(host));
            Assert.That(infested.ControlTimeEnd, Is.Not.Null);
            Assert.That(actions.GetActions(host).Any(a => ents.GetComponent<MetaDataComponent>(a.Owner).EntityPrototype?.ID == "ActionCorticalBorerChemMenu"), Is.True);
            var menu = new CorticalChemMenuActionEvent();
            ents.EventBus.RaiseLocalEvent(host, menu, true);
            Assert.That(menu.Handled, Is.True);
            Assert.That(ui.IsUiOpen(worm, CorticalBorerDispenserUiKey.Key, host), Is.True);
            system.UpdateChems(borer, 200);
            ui.RaiseUiMessage(worm, CorticalBorerDispenserUiKey.Key,
                new CorticalBorerDispenserSetInjectAmountMessage(5) { Actor = host });
            Assert.That(borer.Comp.InjectAmount, Is.EqualTo(5));
            ui.RaiseUiMessage(worm, CorticalBorerDispenserUiKey.Key,
                new CorticalBorerDispenserInjectMessage("Epinephrine") { Actor = host });
            Assert.That(borer.Comp.ChemicalPoints, Is.EqualTo(150));
            Assert.That(system.TryToggleCheckBlood(borer, host), Is.True);
            Assert.That(ui.IsUiOpen(worm, HealthAnalyzerUiKey.Key, host), Is.True);
            system.EndControl((host, infested));
            Assert.That(wormMind.Comp.OwnedEntity, Is.EqualTo(worm));
            Assert.That(hostMind.Comp.OwnedEntity, Is.EqualTo(host));
            Assert.That(ui.IsUiOpen(worm, CorticalBorerDispenserUiKey.Key, host), Is.False);
            Assert.That(ui.IsUiOpen(worm, HealthAnalyzerUiKey.Key, host), Is.False);
        });
        await pair.RunTicksSync(3);
        await pair.CleanReturnAsync();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task LeavingControlledHostFreesBothBodies(bool deleteHost)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true, DummyTicker = false });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var ents = server.EntMan;
        var minds = server.System<SharedMindSystem>();
        var system = server.System<CorticalBorerSystem>();
        var hostSession = (await server.AddDummySessions(1)).Single();
        await pair.RunTicksSync(5);
        EntityUid worm = default, host = default;
        Entity<MindComponent> wormMind = default, hostMind = default;
        await server.WaitAssertion(() =>
        {
            worm = ents.SpawnEntity("MobCorticalBorer", map.GridCoords);
            host = ents.SpawnEntity("MobHuman", map.GridCoords);
            wormMind = minds.CreateMind(pair.Player!.UserId, "Borer");
            hostMind = minds.CreateMind(hostSession.UserId, "Host");
            minds.TransferTo(wormMind.Owner, worm);
            minds.TransferTo(hostMind.Owner, host);
            Assert.That(ents.GetComponent<GhostRoleComponent>(worm).Taken, Is.True);
            var borer = new Entity<CorticalBorerComponent>(worm, ents.GetComponent<CorticalBorerComponent>(worm));
            system.InfestTarget(borer, host);
            system.TakeControlHost(borer, ents.GetComponent<CorticalBorerInfestedComponent>(host));
            Assert.That(pair.Player.AttachedEntity, Is.EqualTo(host));
            Assert.That(ents.GetComponent<MetaDataComponent>(hostSession.AttachedEntity!.Value).EntityName,
                Is.EqualTo(ents.GetComponent<MetaDataComponent>(host).EntityName));

            if (deleteHost)
                ents.DeleteEntity(host);
            else
                Assert.That(server.System<GhostSystem>().OnGhostAttempt(wormMind.Owner, false), Is.True);
        });
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            var borer = ents.GetComponent<CorticalBorerComponent>(worm);
            Assert.That(borer.ControlingHost, Is.False);
            Assert.That(borer.Host, Is.Null);
            if (deleteHost)
            {
                Assert.That(wormMind.Comp.OwnedEntity, Is.EqualTo(worm));
                Assert.That(pair.Player!.AttachedEntity, Is.EqualTo(worm));
                Assert.That(ents.HasComponent<GhostComponent>(hostSession.AttachedEntity), Is.True);
                return;
            }

            Assert.That(ents.HasComponent<GhostComponent>(pair.Player!.AttachedEntity), Is.True);
            Assert.That(hostMind.Comp.OwnedEntity, Is.EqualTo(host));
            Assert.That(hostSession.AttachedEntity, Is.EqualTo(host));
            Assert.That(minds.TryGetMind(worm, out _, out _), Is.False);
            Assert.That(ents.GetComponent<GhostRoleComponent>(worm).Taken, Is.False);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task SoullessHostControlHasNoTimerOrEgg()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var ents = server.EntMan;
        var minds = server.System<SharedMindSystem>();
        var system = server.System<CorticalBorerSystem>();
        var actions = server.System<SharedActionsSystem>();
        EntityUid worm = default, host = default;
        await server.WaitAssertion(() =>
        {
            worm = ents.SpawnEntity("MobCorticalBorer", map.GridCoords);
            host = ents.SpawnEntity("MobHuman", map.GridCoords);
            var wormMind = minds.CreateMind(null, "Borer");
            minds.TransferTo(wormMind.Owner, worm);
            var borer = new Entity<CorticalBorerComponent>(worm, ents.GetComponent<CorticalBorerComponent>(worm));
            system.InfestTarget(borer, host);
            var infestation = ents.GetComponent<CorticalBorerInfestedComponent>(host);
            system.TakeControlHost(borer, infestation);
            Assert.That(infestation.ControlTimeEnd, Is.Null);
            Assert.That(borer.Comp.ControlingHost, Is.True);
            Assert.That(actions.GetActions(host).Any(a =>
                ents.GetComponent<MetaDataComponent>(a.Owner).EntityPrototype?.ID == "ActionLayEggHost"), Is.False);
        });
        await pair.RunTicksSync(1350);
        await server.WaitAssertion(() =>
        {
            var borer = ents.GetComponent<CorticalBorerComponent>(worm);
            Assert.That(borer.ControlingHost, Is.True);
            Assert.That(ents.GetComponent<CorticalBorerInfestedComponent>(host).ControlTimeEnd, Is.Null);
            system.EndControl((host, ents.GetComponent<CorticalBorerInfestedComponent>(host)));
            Assert.That(borer.ControlingHost, Is.False);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task SugarBlocksChemistryAndSurgeryEjectsBorer()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var ents = server.EntMan;
        var system = server.System<CorticalBorerSystem>();
        var statuses = server.System<Content.Shared.StatusEffectNew.StatusEffectsSystem>();
        var proto = server.ResolveDependency<IPrototypeManager>();
        await server.WaitAssertion(() =>
        {
            var worm = ents.SpawnEntity("MobCorticalBorer", map.GridCoords);
            var host = ents.SpawnEntity("MobHuman", map.GridCoords);
            var borer = new Entity<CorticalBorerComponent>(worm, ents.GetComponent<CorticalBorerComponent>(worm));
            system.InfestTarget(borer, host);
            system.UpdateChems(borer, 250);
            Assert.That(statuses.TryAddStatusEffectDuration(host, "CorticalBorerProtection", TimeSpan.FromSeconds(60)), Is.True);
            Assert.That(system.CanUseAbility(borer, host), Is.False);
            Assert.That(system.TryInjectHost(borer, proto.Index<CorticalBorerChemicalPrototype>("borerEpinephrine"), 5), Is.False);
            Assert.That(borer.Comp.ChemicalPoints, Is.EqualTo(250));
            var check = new Content.Goobstation.Common._Reserve.CorticalBorer.CheckCorticalBorerEvent();
            ents.EventBus.RaiseLocalEvent(host, ref check);
            Assert.That(check.Found, Is.True);
            var eject = new Content.Goobstation.Common._Reserve.CorticalBorer.EjectCorticalBorerEvent();
            ents.EventBus.RaiseLocalEvent(host, ref eject);
            Assert.That(borer.Comp.Host, Is.Null);
        });
        await pair.RunTicksSync(3);
        await pair.CleanReturnAsync();
    }

}
