using System.Linq;
using Content.Server.Power.Components;
using Content.Server.Ghost.Roles.Components;
using Content.Server.StationEvents.Components;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Ghost.Roles.Components;
using Content.Shared.Research.Prototypes;
using Content.Shared.Shuttles.Systems;
using Content.Shared.Storage;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._Reserve.InteQ;

[TestFixture]
public sealed class InteQArmoryTest
{
    [Test]
    public async Task ArmoryAndPowerNetwork()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.ResolveDependency<IEntityManager>();
        var maps = entities.System<SharedMapSystem>();
        var loader = entities.System<MapLoaderSystem>();
        var slots = entities.System<ItemSlotsSystem>();
        var shuttles = entities.System<SharedShuttleSystem>();
        MapId mapId = default;
        EntityUid gridUid = default;
        try
        {
            await server.WaitAssertion(() =>
            {
                maps.CreateMap(out mapId);
                Assert.That(loader.TryLoadGrid(mapId, new ResPath("/Maps/_Reserve/InteQ/InteQ_Sizo.yml"), out var grid), Is.True);
                gridUid = grid.Value.Owner;
                Assert.That(shuttles.CanDraw(gridUid), Is.False);
                var all = entities.EntityQueryEnumerator<MetaDataComponent, TransformComponent>();
                var lecterCases = 0;
                var smgCases = 0;
                while (all.MoveNext(out var uid, out var meta, out var transform))
                {
                    if (transform.MapID != mapId || meta.EntityPrototype is not { } proto)
                        continue;
                    Assert.That(proto.ID, Is.Not.AnyOf("WeaponLightMachineGunRPD", "MagazineLightMachineGunRPD", "WeaponRifleInteQAKM", "DefaultStationBeaconInteQSizo73", "SpawnNukeBot"));
                    if (proto.ID != "CaseInteQLecter" && proto.ID != "CaseInteQSMG")
                        continue;
                    var items = entities.GetComponent<StorageComponent>(uid).Container.ContainedEntities;
                    string Id(EntityUid item) => entities.GetComponent<MetaDataComponent>(item).EntityPrototype!.ID;
                    if (proto.ID == "CaseInteQLecter")
                    {
                        lecterCases++;
                        Assert.That(items.Select(Id), Is.EquivalentTo(new[] { "WeaponRifleLecterInteQLoaded", "MagazineRifle", "MagazineRifle", "MagazineRifle", "MagazineBoxRifleInteQ" }));
                        var rifle = items.Single(x => Id(x) == "WeaponRifleLecterInteQLoaded");
                        var magazine = slots.GetItemOrNull(rifle, "gun_magazine");
                        var chamber = slots.GetItemOrNull(rifle, "gun_chamber");
                        Assert.That(magazine, Is.Not.Null);
                        Assert.That(chamber, Is.Not.Null);
                        Assert.That(Id(magazine.Value), Is.EqualTo("MagazineRifle"));
                        Assert.That(Id(chamber.Value), Is.EqualTo("CartridgeRifle"));
                        Assert.That(entities.GetComponent<ChamberMagazineAmmoProviderComponent>(rifle).BoltClosed, Is.True);
                        Assert.That(entities.GetComponent<BallisticAmmoProviderComponent>(magazine.Value).Count, Is.EqualTo(25));
                    }
                    else
                    {
                        smgCases++;
                        Assert.That(items.Select(Id), Is.EquivalentTo(new[] { "WeaponSubMachineGunInteQSMG", "MagazinePistolSubMachineGun", "MagazinePistolSubMachineGun", "MagazineBoxPistolInteQ" }));
                        var smg = items.Single(x => Id(x) == "WeaponSubMachineGunInteQSMG");
                        Assert.That(entities.GetComponent<GunComponent>(smg).FireRate, Is.EqualTo(5));
                    }
                }
                Assert.That(lecterCases, Is.EqualTo(1));
                Assert.That(smgCases, Is.EqualTo(2));
            });
            await server.WaitRunTicks(20);
            await server.WaitAssertion(() =>
            {
                var generators = entities.EntityQuery<PowerSupplierComponent, MetaDataComponent, TransformComponent>()
                    .Where(x => x.Item3.GridUid == gridUid && x.Item2.EntityPrototype?.ID == "GeneratorBasic15kW")
                    .Select(x => x.Item1)
                    .ToArray();
                Assert.That(generators.Length, Is.EqualTo(4));
                Assert.That(generators.All(x => x.Enabled && x.MaxSupply == 27000 && x.Net != null), Is.True);
                Assert.That(generators.Select(x => x.Net).Distinct().Count(), Is.EqualTo(1));
            });
        }
        finally
        {
            await server.WaitPost(() => maps.DeleteMap(mapId));
        }
        await server.WaitRunTicks(1);
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task AgentAndAmmoPrototypes()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.ResolveDependency<IEntityManager>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var factory = server.ResolveDependency<IComponentFactory>();
        var map = await pair.CreateTestMap();
        await server.WaitAssertion(() =>
        {
            foreach (var id in new[] { "MagazineBoxPistolInteQ", "MagazineBoxRifleInteQ", "MagazineBoxShotgunInteQ" })
                Assert.That(prototypes.Index<LatheRecipePrototype>(id).Materials["Steel"], Is.EqualTo(1600));
            var rule = prototypes.Index<EntityPrototype>("InteQAgentInvasion");
            Assert.That(rule.TryGetComponent<RandomSpawnRuleComponent>(out var spawn, factory), Is.True);
            Assert.That(spawn.Prototype.Id, Is.EqualTo("SpawnPointGhostInteQAgent"));
            var marker = entities.SpawnEntity(spawn.Prototype, map.GridCoords);
            var role = entities.GetComponent<GhostRoleComponent>(marker);
            Assert.That(role.AllowMovement && role.AllowSpeech, Is.True);
            Assert.That(role.MindRoles.Select(x => x.Id), Does.Contain("MindRoleGhostRoleSoloAntagonist"));
            Assert.That(entities.GetComponent<GhostRoleMobSpawnerComponent>(marker).Prototype!.Value.Id, Is.EqualTo("MobInteQAgent"));
        });
        await pair.CleanReturnAsync();
    }
}
