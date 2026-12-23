// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Server.Guardian;
using Content.Server._Reserve.Holoparasites;
using Content.Shared._Reserve.Holoparasites;
using Content.Shared.Actions;
using Content.Shared.Polymorph;
using System.Linq;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Guardian;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Reserve.Holoparasites;

[TestFixture]
public sealed class ReserveGuardianLinkTest
{
    [TestCase("MobHoloparasiteGuardianStandard", 5f, 6.5f)]
    [TestCase("MobHoloparasiteGuardianAssassin", 10f, 10f)]
    [TestCase("MobHoloparasiteGuardianCharger", 5f, 6.5f)]
    [TestCase("MobHoloparasiteGuardianLightning", 5f, 6.5f)]
    public async Task DamageShareTetherAndHostDeath(string prototype, float range, float expectedDamage)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var ents = server.EntMan;
        var containers = server.System<SharedContainerSystem>();
        var guardianSystem = server.System<GuardianSystem>();
        var transform = server.System<SharedTransformSystem>();
        var damage = server.System<DamageableSystem>();
        var state = server.System<MobStateSystem>();
        EntityUid host = default, spirit = default;
        await server.WaitAssertion(() =>
        {
            host = ents.SpawnEntity("MobHuman", map.GridCoords);
            spirit = ents.SpawnEntity(prototype, map.GridCoords);
            var bond = ents.AddComponent<GuardianHostComponent>(host);
            bond.HostedGuardian = spirit;
            var link = ents.GetComponent<GuardianComponent>(spirit);
            link.Host = host;
            Assert.That(containers.Insert(spirit, bond.GuardianContainer), Is.True);
            ents.EventBus.RaiseLocalEvent(spirit, new GuardianLinkedToHostEvent(host), true);
            Assert.That(ents.GetComponent<ReserveGuardianComponent>(spirit).PermissionAction, Is.Not.Null);
            guardianSystem.ToggleGuardian(host, bond);
            Assert.That(link.GuardianLoose, Is.True);

            var hostDamage = ents.GetComponent<DamageableComponent>(host);
            var before = hostDamage.Damage.DamageDict.TryGetValue("Blunt", out var initial) ? initial : default;
            damage.ChangeDamage(spirit, new DamageSpecifier { DamageDict = { ["Blunt"] = 10 } }, ignoreResistances: true);
            Assert.That((hostDamage.Damage.DamageDict["Blunt"] - before).Float(), Is.EqualTo(expectedDamage).Within(.02f));

            var sx = ents.GetComponent<TransformComponent>(spirit);
            var hx = ents.GetComponent<TransformComponent>(host);
            transform.SetLocalPosition(spirit, sx.LocalPosition + new Vector2(range + 3f, 0), sx);
            Assert.That(transform.InRange(sx.Coordinates, hx.Coordinates, range + .05f), Is.True);
            transform.SetLocalPosition(host, hx.LocalPosition + new Vector2(range + 3f, 0), hx);
            Assert.That(transform.InRange(sx.Coordinates, hx.Coordinates, range + .05f), Is.True);
            Assert.That(link.GuardianLoose, Is.True);

            state.ChangeMobState(host, MobState.Dead);
            Assert.That(ents.HasComponent<GuardianHostComponent>(host), Is.False);
        });
        await pair.RunTicksSync(3);
        await server.WaitAssertion(() =>
        {
            Assert.That(ents.EntityExists(spirit), Is.False);
            Assert.That(server.System<SharedActionsSystem>().GetActions(host)
                .Select(action => ents.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID),
                Does.Not.Contain("ActionReserveHoloparasitePermission"));
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task PermissionFollowsGuardianAcrossHostTransferAndDoesNotAffectLegacy()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var ents = server.EntMan;
        var containers = server.System<SharedContainerSystem>();
        var actions = server.System<SharedActionsSystem>();
        await server.WaitAssertion(() =>
        {
            var host = ents.SpawnEntity("MobHuman", map.GridCoords);
            var newHost = ents.SpawnEntity("MobDwarf", map.GridCoords);
            var guardian = ents.SpawnEntity("MobHoloparasiteGuardianStandard", map.GridCoords);
            var bond = ents.AddComponent<GuardianHostComponent>(host);
            bond.HostedGuardian = guardian;
            ents.GetComponent<GuardianComponent>(guardian).Host = host;
            Assert.That(containers.Insert(guardian, bond.GuardianContainer), Is.True);
            ents.EventBus.RaiseLocalEvent(guardian, new GuardianLinkedToHostEvent(host), true);
            ents.EventBus.RaiseLocalEvent(host, new ReserveGuardianPermissionEvent(), true);
            var reserve = ents.GetComponent<ReserveGuardianComponent>(guardian);
            Assert.That(reserve.AllowSelfManifest, Is.False);
            var oldAction = reserve.PermissionAction;
            var poly = new PolymorphedEvent(host, newHost, false);
            ents.EventBus.RaiseLocalEvent(host, ref poly, true);
            Assert.That(reserve.PermissionHost, Is.EqualTo(newHost));
            Assert.That(reserve.AllowSelfManifest, Is.False);
            Assert.That(reserve.PermissionAction, Is.Not.Null.And.Not.EqualTo(oldAction));
            Assert.That(actions.GetActions(host).Select(a => ents.GetComponent<MetaDataComponent>(a.Owner).EntityPrototype?.ID),
                Does.Not.Contain("ActionReserveHoloparasitePermission"));
            Assert.That(actions.GetActions(newHost).Select(a => ents.GetComponent<MetaDataComponent>(a.Owner).EntityPrototype?.ID)
                .Count(id => id == "ActionReserveHoloparasitePermission"), Is.EqualTo(1));
            Assert.That(ents.GetComponent<GuardianHostComponent>(newHost).GuardianContainer.Contains(guardian), Is.True);

            var classic = ents.SpawnEntity("MobHoloparasiteGuardian", map.GridCoords);
            var classicHost = ents.SpawnEntity("MobHuman", map.GridCoords);
            var classicBond = ents.AddComponent<GuardianHostComponent>(classicHost);
            classicBond.HostedGuardian = classic;
            ents.GetComponent<GuardianComponent>(classic).Host = classicHost;
            Assert.That(containers.Insert(classic, classicBond.GuardianContainer), Is.True);
            ents.EventBus.RaiseLocalEvent(classic, new GuardianLinkedToHostEvent(classicHost), true);
            Assert.That(actions.GetActions(classicHost).Select(a => ents.GetComponent<MetaDataComponent>(a.Owner).EntityPrototype?.ID),
                Does.Not.Contain("ActionReserveHoloparasitePermission"));
        });
        await pair.CleanReturnAsync();
    }
}
