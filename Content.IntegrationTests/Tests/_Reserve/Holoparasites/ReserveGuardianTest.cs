// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Server._Reserve.Holoparasites;
using Content.Server.Atmos.Components;
using Content.Server.Guardian;
using Content.Shared._Reserve.Holoparasites;
using Content.Shared._White.RadialSelector;
using Content.Shared.Actions;
using Content.Shared.CombatMode;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Guardian;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction.Events;
using Content.Shared.Mind;
using Content.Shared.Movement.Components;
using Content.Shared.Stealth.Components;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Physics;
using Robust.Shared.Player;

namespace Content.IntegrationTests.Tests._Reserve.Holoparasites;

[TestFixture]
public sealed class ReserveGuardianTest
{
    private static void Link(IEntityManager entities, SharedContainerSystem containers, EntityUid host, EntityUid spirit)
    {
        var bond = entities.AddComponent<GuardianHostComponent>(host);
        bond.HostedGuardian = spirit;
        entities.GetComponent<GuardianComponent>(spirit).Host = host;
        Assert.That(containers.Insert(spirit, bond.GuardianContainer), Is.True);
    }

    private static string?[] Actions(IEntityManager entities, SharedActionsSystem actions, EntityUid uid)
        => actions.GetActions(uid)
            .Select(action => entities.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID)
            .ToArray();

    [TestCase("MobHoloparasiteGuardianStandard", 5f, .65f, 20f, 1.8f, 4f, 5.5f)]
    [TestCase("MobHoloparasiteGuardianAssassin", 10f, 1f, 14f, 2f, 4f, 5.5f)]
    [TestCase("MobHoloparasiteGuardianCharger", 5f, .65f, 15f, 2.5f, 6f, 7.5f)]
    [TestCase("MobHoloparasiteGuardianLightning", 5f, .65f, 5f, 1.8f, 4f, 5.5f)]
    public async Task VariantStatsAndActions(string prototype, float range, float share, float blunt, float rate, float walk, float sprint)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var containers = server.System<SharedContainerSystem>();
        var actions = server.System<SharedActionsSystem>();
        await server.WaitAssertion(() =>
        {
            var host = entities.SpawnEntity("MobHuman", map.GridCoords);
            var spirit = entities.SpawnEntity(prototype, map.GridCoords);
            Link(entities, containers, host, spirit);
            var bond = entities.GetComponent<GuardianHostComponent>(host);
            var link = entities.GetComponent<GuardianComponent>(spirit);
            var melee = entities.GetComponent<MeleeWeaponComponent>(spirit);
            var speed = entities.GetComponent<MovementSpeedModifierComponent>(spirit);
            Assert.Multiple(() =>
            {
                Assert.That(link.DistanceAllowed, Is.EqualTo(range));
                Assert.That(link.DamageShare, Is.EqualTo(share));
                Assert.That(melee.Damage.DamageDict["Blunt"].Float(), Is.EqualTo(blunt));
                Assert.That(melee.AttackRate, Is.EqualTo(rate));
                Assert.That(speed.BaseWalkSpeed, Is.EqualTo(walk));
                Assert.That(speed.BaseSprintSpeed, Is.EqualTo(sprint));
                Assert.That(entities.HasComponent<GuardianPhaseComponent>(spirit), Is.EqualTo(prototype.EndsWith("Assassin")));
                Assert.That(entities.HasComponent<GuardianChargedStrikeComponent>(spirit), Is.EqualTo(prototype.EndsWith("Charger")));
                Assert.That(entities.HasComponent<GuardianDischargeComponent>(spirit), Is.EqualTo(prototype.EndsWith("Lightning")));
                Assert.That(Actions(entities, actions, spirit).Count(name => name == "ActionReserveHoloparasiteManifest"), Is.EqualTo(1));
                Assert.That(Actions(entities, actions, spirit).Count(name => name == "ActionTelepathyGuardian"), Is.EqualTo(1));
                Assert.That(Actions(entities, actions, spirit), Does.Not.Contain("ActionSelfToggleGuardian"));
                Assert.That(Actions(entities, actions, host).Count(name => name == "ActionToggleGuardian"), Is.EqualTo(1));
            });

            entities.EventBus.RaiseLocalEvent(spirit, new ReserveGuardianManifestEvent(), true);
            Assert.That(link.GuardianLoose, Is.True);
            Assert.That(bond.GuardianContainer.Contains(spirit), Is.False);
            entities.EventBus.RaiseLocalEvent(spirit, new ReserveGuardianManifestEvent(), true);
            Assert.That(bond.GuardianContainer.Contains(spirit), Is.True);

            // A locker must not prevent recall, but release into the locker must fail.
            entities.EventBus.RaiseLocalEvent(host, new GuardianToggleActionEvent(), true);
            var storage = entities.SpawnEntity(null, map.GridCoords);
            var slot = containers.EnsureContainer<ContainerSlot>(storage, "guardian-test-locker");
            Assert.That(containers.Insert(host, slot), Is.True);
            entities.EventBus.RaiseLocalEvent(host, new GuardianToggleActionEvent(), true);
            Assert.That(bond.GuardianContainer.Contains(spirit), Is.True);
            var blockedManifest = new ReserveGuardianManifestEvent();
            entities.EventBus.RaiseLocalEvent(spirit, blockedManifest, true);
            Assert.That(blockedManifest.Handled, Is.True);
            Assert.That(link.GuardianLoose, Is.False);
            entities.EventBus.RaiseLocalEvent(host, new GuardianToggleActionEvent(), true);
            Assert.That(link.GuardianLoose, Is.False);
        });
        await pair.RunTicksSync(3);
        await pair.CleanReturnAsync();
    }

    [TestCase("MobHoloparasiteGuardianStandard")]
    [TestCase("MobHoloparasiteGuardianAssassin")]
    [TestCase("MobHoloparasiteGuardianCharger")]
    [TestCase("MobHoloparasiteGuardianLightning")]
    public async Task InjectionUsesOnlySelectedClass(string selected)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true, DummyTicker = false });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var hands = server.System<SharedHandsSystem>();
        var minds = server.System<SharedMindSystem>();
        EntityUid host = default;
        EntityUid device = default;

        await server.WaitAssertion(() =>
        {
            host = entities.SpawnEntity("MobHuman", map.GridCoords);
            var mind = minds.CreateMind(pair.Player!.UserId, "Reserve guardian test");
            minds.TransferTo(mind.Owner, host);
            device = entities.SpawnEntity("HoloparasiteInjector", map.GridCoords);
            Assert.That(hands.TryPickup(host, device), Is.True);
            var selection = entities.GetComponent<GuardianClassSelectorComponent>(device);
            Assert.That(selection.Options.Count, Is.EqualTo(4));

            var use = new UseInHandEvent(host);
            entities.EventBus.RaiseLocalEvent(device, use);
            Assert.That(use.Handled, Is.True);
            Assert.That(selection.InjectionTarget, Is.EqualTo(host));
            entities.EventBus.RaiseLocalEvent(device, new RadialSelectorSelectedMessage("MobHoloClownGuardian") { Actor = host });
            Assert.That(selection.InjectionTarget, Is.EqualTo(host));
            entities.EventBus.RaiseLocalEvent(device, new RadialSelectorSelectedMessage(selected) { Actor = host });
            Assert.That(selection.InjectionTarget, Is.Null);
        });
        await pair.RunTicksSync(400);
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.GetComponent<GuardianCreatorComponent>(device).Used, Is.True);
            var spirit = entities.GetComponent<GuardianHostComponent>(host).HostedGuardian;
            Assert.That(spirit, Is.Not.Null);
            Assert.That(entities.GetComponent<MetaDataComponent>(spirit!.Value).EntityPrototype!.ID, Is.EqualTo(selected));
            var permission = entities.GetComponent<ReserveGuardianComponent>(spirit.Value);
            Assert.That(permission.AllowSelfManifest, Is.True);
            Assert.That(permission.PermissionHost, Is.EqualTo(host));
            Assert.That(Actions(entities, server.System<SharedActionsSystem>(), host)
                .Count(name => name == "ActionReserveHoloparasitePermission"), Is.EqualTo(1));
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task OtherGuardiansRemainUnmodified()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var actions = server.System<SharedActionsSystem>();
        await server.WaitAssertion(() =>
        {
            foreach (var legacy in new[] { "MobHoloparasiteGuardian", "MobHoloClownGuardian", "MobIfritGuardian" })
            {
                var old = entities.SpawnEntity(legacy, map.GridCoords);
                Assert.That(entities.HasComponent<ReserveGuardianComponent>(old), Is.False);
                Assert.That(Actions(entities, actions, old), Does.Contain("ActionSelfToggleGuardian"));
            }

            foreach (var legacyInjector in new[] { "HoloClownInjector", "MagicalLamp" })
            {
                var device = entities.SpawnEntity(legacyInjector, map.GridCoords);
                Assert.That(entities.HasComponent<GuardianClassSelectorComponent>(device), Is.False);
            }
        });
        await pair.CleanReturnAsync();
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task PhaseEndsAtHost(bool cancelEarly)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var containers = server.System<SharedContainerSystem>();
        EntityUid spirit = default;
        EntityUid host = default;
        await server.WaitAssertion(() =>
        {
            host = entities.SpawnEntity("MobHuman", map.GridCoords);
            spirit = entities.SpawnEntity("MobHoloparasiteGuardianAssassin", map.GridCoords);
            Link(entities, containers, host, spirit);
            var phase = entities.GetComponent<GuardianPhaseComponent>(spirit);
            var link = entities.GetComponent<GuardianComponent>(spirit);
            entities.EventBus.RaiseLocalEvent(spirit, new ReserveGuardianPhaseEvent(), true);
            Assert.That(phase.Deadline, Is.Not.Null);
            Assert.That(link.DistanceAllowed, Is.EqualTo(25f));
            Assert.That(entities.HasComponent<StealthComponent>(spirit), Is.True);
            entities.EventBus.RaiseLocalEvent(spirit, new ReserveGuardianManifestEvent(), true);
            Assert.That(link.GuardianLoose, Is.True);
            if (cancelEarly)
                entities.EventBus.RaiseLocalEvent(spirit, new ReserveGuardianPhaseEvent(), true);
        });
        if (!cancelEarly)
            await pair.RunTicksSync(660);

        await server.WaitAssertion(() =>
        {
            var phase = entities.GetComponent<GuardianPhaseComponent>(spirit);
            var link = entities.GetComponent<GuardianComponent>(spirit);
            Assert.That(phase.Deadline, Is.Null);
            Assert.That(phase.CollisionSnapshot, Is.Empty);
            Assert.That(link.DistanceAllowed, Is.EqualTo(10f));
            Assert.That(entities.HasComponent<StealthComponent>(spirit), Is.False);
            Assert.That(entities.GetComponent<GuardianHostComponent>(host).GuardianContainer.Contains(spirit), Is.True);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task PhaseAmbushAddsDamageOnlyOnce()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var containers = server.System<SharedContainerSystem>();
        var combat = server.System<SharedCombatModeSystem>();
        var weapons = server.System<SharedMeleeWeaponSystem>();
        await server.WaitAssertion(() =>
        {
            var host = entities.SpawnEntity("MobHuman", map.GridCoords.Offset(new Vector2(0f, 1f)));
            var spirit = entities.SpawnEntity("MobHoloparasiteGuardianAssassin", map.GridCoords);
            var victim = entities.SpawnEntity("MobHuman", map.GridCoords.Offset(new Vector2(.75f, 1f)));
            Link(entities, containers, host, spirit);
            entities.EventBus.RaiseLocalEvent(spirit, new ReserveGuardianPhaseEvent(), true);
            entities.EventBus.RaiseLocalEvent(spirit, new ReserveGuardianManifestEvent(), true);
            combat.SetInCombatMode(spirit, true);
            Assert.That(weapons.AttemptLightAttack(spirit, spirit, entities.GetComponent<MeleeWeaponComponent>(spirit), victim), Is.True);
            Assert.That(entities.GetComponent<GuardianPhaseComponent>(spirit).Deadline, Is.Null);
            Assert.That(entities.GetComponent<GuardianHostComponent>(host).GuardianContainer.Contains(spirit), Is.True);
            Assert.That(entities.GetComponent<DamageableComponent>(victim).Damage.DamageDict["Blunt"].Float(),
                Is.EqualTo(56f));
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task PhaseIgnoresStructuresAndRecallsAfterAmbushInsideWall()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var containers = server.System<SharedContainerSystem>();
        var transform = server.System<SharedTransformSystem>();
        await server.WaitAssertion(() =>
        {
            var host = entities.SpawnEntity("MobHuman", map.GridCoords);
            var spirit = entities.SpawnEntity("MobHoloparasiteGuardianAssassin", map.GridCoords);
            var wall = entities.SpawnEntity("WallSolid", map.GridCoords.Offset(new Vector2(2f, 0f)));
            var victim = entities.SpawnEntity("MobHuman", map.GridCoords.Offset(new Vector2(2f, 1f)));
            Link(entities, containers, host, spirit);
            entities.EventBus.RaiseLocalEvent(spirit, new ReserveGuardianPhaseEvent(), true);
            entities.EventBus.RaiseLocalEvent(spirit, new ReserveGuardianManifestEvent(), true);
            transform.SetCoordinates(spirit, entities.GetComponent<TransformComponent>(wall).Coordinates);
            var phase = entities.GetComponent<GuardianPhaseComponent>(spirit);
            var link = entities.GetComponent<GuardianComponent>(spirit);
            var damage = entities.GetComponent<MeleeWeaponComponent>(spirit).Damage;
            var wallDamage = entities.GetComponent<DamageableComponent>(wall).TotalDamage;
            entities.EventBus.RaiseLocalEvent(spirit, new MeleeHitEvent(new List<EntityUid> { wall }, spirit, spirit,
                damage, null, map.GridCoords), true);
            Assert.That(phase.Deadline, Is.Not.Null);
            Assert.That(link.GuardianLoose, Is.True);
            Assert.That(entities.GetComponent<DamageableComponent>(wall).TotalDamage, Is.EqualTo(wallDamage));

            entities.EventBus.RaiseLocalEvent(spirit, new MeleeHitEvent(new List<EntityUid> { victim }, spirit, spirit,
                damage, null, map.GridCoords), true);
            Assert.That(phase.Deadline, Is.Null);
            Assert.That(phase.CollisionSnapshot, Is.Empty);
            Assert.That(link.GuardianLoose, Is.False);
            Assert.That(link.DistanceAllowed, Is.EqualTo(10f));
            Assert.That(entities.GetComponent<GuardianHostComponent>(host).GuardianContainer.Contains(spirit), Is.True);
            Assert.That(entities.GetComponent<DamageableComponent>(victim).Damage.DamageDict["Blunt"].Float(),
                Is.EqualTo(42f));
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ChargedAttackConsumesOnlyOnHitAndDropsHeldObjects()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var hands = server.System<SharedHandsSystem>();
        var containers = server.System<SharedContainerSystem>();
        await server.WaitAssertion(() =>
        {
            var host = entities.SpawnEntity("MobHuman", map.GridCoords);
            var spirit = entities.SpawnEntity("MobHoloparasiteGuardianCharger", map.GridCoords);
            var victim = entities.SpawnEntity("MobHuman", map.GridCoords);
            var held = entities.SpawnEntity("Crowbar", map.GridCoords);
            Assert.That(hands.TryPickup(victim, held), Is.True);
            Link(entities, containers, host, spirit);
            entities.EventBus.RaiseLocalEvent(spirit, new ReserveGuardianManifestEvent(), true);
            entities.EventBus.RaiseLocalEvent(spirit, new ReserveGuardianDisarmEvent(), true);
            var charge = entities.GetComponent<GuardianChargedStrikeComponent>(spirit);
            Assert.That(charge.Charged, Is.True);

            entities.EventBus.RaiseLocalEvent(spirit, new MeleeHitEvent(new List<EntityUid>(), spirit, spirit,
                new DamageSpecifier(), null, map.GridCoords), true);
            Assert.That(charge.Charged, Is.True);
            var wall = entities.SpawnEntity("WallSolid", map.GridCoords.Offset(new Vector2(2f, 0f)));
            entities.EventBus.RaiseLocalEvent(spirit, new MeleeHitEvent(new List<EntityUid> { wall }, spirit, spirit,
                new DamageSpecifier(), null, map.GridCoords), true);
            Assert.That(charge.Charged, Is.True);
            entities.EventBus.RaiseLocalEvent(spirit, new MeleeHitEvent(new List<EntityUid> { victim }, spirit, spirit,
                new DamageSpecifier(), null, map.GridCoords), true);
            Assert.That(charge.Charged, Is.False);
            Assert.That(hands.IsHolding(victim, held, out _), Is.False);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task LightningDealsAdditionalShock()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var combat = server.System<SharedCombatModeSystem>();
        var weapons = server.System<SharedMeleeWeaponSystem>();
        EntityUid victim = default;
        await server.WaitAssertion(() =>
        {
            var host = entities.SpawnEntity("MobHuman", map.GridCoords.Offset(new Vector2(0f, 1f)));
            var spirit = entities.SpawnEntity("MobHoloparasiteGuardianLightning", map.GridCoords);
            victim = entities.SpawnEntity("MobHuman", map.GridCoords.Offset(new Vector2(.75f, 0f)));
            entities.AddComponent<PressureImmunityComponent>(victim);
            var link = entities.GetComponent<GuardianComponent>(spirit);
            link.Host = host;
            link.GuardianLoose = true;
            combat.SetInCombatMode(spirit, true);
            Assert.That(weapons.AttemptLightAttack(spirit, spirit, entities.GetComponent<MeleeWeaponComponent>(spirit), victim), Is.True);
            Assert.That(entities.GetComponent<DamageableComponent>(victim).Damage.DamageDict["Blunt"].Float(), Is.EqualTo(5f));
        });
        await pair.RunTicksSync(20);
        await server.WaitAssertion(() =>
            Assert.That(entities.GetComponent<DamageableComponent>(victim).Damage.DamageDict["Shock"].Float(), Is.GreaterThan(15f)));
        await pair.CleanReturnAsync();
    }
}
