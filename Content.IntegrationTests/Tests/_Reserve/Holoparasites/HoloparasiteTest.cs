#nullable enable
using System.Collections.Generic;
using Content.Server.Guardian;
using Content.Shared._Reserve.Holoparasites;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Damage;
using Content.Shared.Hands.EntitySystems;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Content.Shared._White.RadialSelector;
using Content.Shared.Interaction.Events;
using Content.Shared.Mind;
using Robust.Shared.Player;

namespace Content.IntegrationTests.Tests._Reserve.Holoparasites;

[TestFixture]
public sealed class HoloparasiteTest
{
    [TestCase("MobHoloparasiteGuardianStandart", HoloparasiteKind.Classic, 6f, .5f)]
    [TestCase("MobHoloparasiteGuardianAssasin", HoloparasiteKind.Assassin, 10f, 1f)]
    [TestCase("MobHoloparasiteGuardianCharger", HoloparasiteKind.Charger, 5f, .65f)]
    [TestCase("MobHoloparasiteGuardianLighting", HoloparasiteKind.Lightning, 5f, .65f)]
    public async Task ClassConfiguration(string prototype, HoloparasiteKind kind, float range, float share)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        await server.WaitAssertion(() =>
        {
            var guardian = entities.SpawnEntity(prototype, map.GridCoords);
            var link = entities.GetComponent<GuardianComponent>(guardian);
            var power = entities.GetComponent<HoloparasitePowerComponent>(guardian);
            Assert.That(power.Kind, Is.EqualTo(kind));
            Assert.That(link.DistanceAllowed, Is.EqualTo(range));
            Assert.That(link.DamageShare, Is.EqualTo(share));
            var clown = entities.SpawnEntity("MobHoloClownGuardian", map.GridCoords);
            var ifrit = entities.SpawnEntity("MobIfritGuardian", map.GridCoords);
            Assert.That(entities.HasComponent<HoloparasitePowerComponent>(clown), Is.False);
            Assert.That(entities.HasComponent<HoloparasitePowerComponent>(ifrit), Is.False);
        });
        await pair.RunTicksSync(5);
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task AssassinPowerResetsOnRecall()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var containers = server.System<SharedContainerSystem>();
        var guardians = server.System<GuardianSystem>();
        await server.WaitAssertion(() =>
        {
            var host = entities.SpawnEntity("MobHuman", map.GridCoords);
            var guardian = entities.SpawnEntity("MobHoloparasiteGuardianAssasin", map.GridCoords);
            var hostComp = entities.AddComponent<GuardianHostComponent>(host);
            hostComp.HostedGuardian = guardian;
            var guardianComp = entities.GetComponent<GuardianComponent>(guardian);
            guardianComp.Host = host;
            Assert.That(containers.Insert(guardian, hostComp.GuardianContainer), Is.True);
            var power = entities.GetComponent<HoloparasitePowerComponent>(guardian);
            var ev = new HoloparasitePowerActionEvent();
            entities.EventBus.RaiseLocalEvent(guardian, ev, true);
            Assert.That(power.Active, Is.True);
            Assert.That(guardianComp.DistanceAllowed, Is.EqualTo(25f));
            guardians.ToggleGuardian(host, hostComp);
            Assert.That(guardianComp.GuardianLoose, Is.True);
            guardians.ToggleGuardian(host, hostComp);
            Assert.That(power.Active, Is.False);
            Assert.That(guardianComp.DistanceAllowed, Is.EqualTo(10f));
        });
        await pair.RunTicksSync(5);
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task InjectorCreatesSelectedClass()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true, DummyTicker = false });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var hands = server.System<SharedHandsSystem>();
        var minds = server.System<SharedMindSystem>();
        EntityUid host = default;
        EntityUid injector = default;
        await server.WaitAssertion(() =>
        {
            host = entities.SpawnEntity("MobHuman", map.GridCoords);
            var mind = minds.CreateMind(pair.Player!.UserId, "Guardian host");
            minds.TransferTo(mind.Owner, host);
            injector = entities.SpawnEntity("HoloparasiteInjector", map.GridCoords);
            Assert.That(hands.TryPickup(host, injector), Is.True);
            var use = new UseInHandEvent(host);
            entities.EventBus.RaiseLocalEvent(injector, use);
            Assert.That(use.Handled, Is.True);
            Assert.That(entities.HasComponent<HoloparasiteSelectionComponent>(injector), Is.True);
            // Arbitrary prototypes cannot be selected by a crafted UI message.
            entities.EventBus.RaiseLocalEvent(injector, new RadialSelectorSelectedMessage("MobHoloClownGuardian") { Actor = host });
            Assert.That(entities.GetComponent<GuardianCreatorComponent>(injector).Used, Is.False);
            entities.EventBus.RaiseLocalEvent(injector, new RadialSelectorSelectedMessage("MobHoloparasiteGuardianCharger") { Actor = host });
        });
        await pair.RunTicksSync(400);
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.GetComponent<GuardianCreatorComponent>(injector).Used, Is.True);
            var guardian = entities.GetComponent<GuardianHostComponent>(host).HostedGuardian;
            Assert.That(guardian, Is.Not.Null);
            Assert.That(entities.GetComponent<HoloparasitePowerComponent>(guardian!.Value).Kind, Is.EqualTo(HoloparasiteKind.Charger));
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ChargedStrikeDisarms()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var hands = server.System<SharedHandsSystem>();
        await server.WaitAssertion(() =>
        {
            var host = entities.SpawnEntity("MobHuman", map.GridCoords);
            var guardian = entities.SpawnEntity("MobHoloparasiteGuardianCharger", map.GridCoords);
            var target = entities.SpawnEntity("MobHuman", map.GridCoords);
            var item = entities.SpawnEntity("Crowbar", map.GridCoords);
            Assert.That(hands.TryPickup(target, item), Is.True);
            var link = entities.GetComponent<GuardianComponent>(guardian);
            link.Host = host;
            link.GuardianLoose = true;
            var power = entities.GetComponent<HoloparasitePowerComponent>(guardian);
            entities.EventBus.RaiseLocalEvent(guardian, new HoloparasitePowerActionEvent(), true);
            Assert.That(power.Active, Is.True);
            var hit = new MeleeHitEvent(new List<EntityUid> { target }, guardian, guardian,
                new DamageSpecifier(), null, map.GridCoords);
            entities.EventBus.RaiseLocalEvent(guardian, hit, true);
            Assert.That(power.Active, Is.False);
            Assert.That(hands.IsHolding(target, item, out _), Is.False);
        });
        await pair.RunTicksSync(5);
        await pair.CleanReturnAsync();
    }
}
