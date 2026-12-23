// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Goobstation.Shared.Xenobiology.Components;
using Content.Shared.NameIdentifier;
using Content.Shared.Nutrition.EntitySystems;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Map;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._Reserve.Xenobiology;

[TestFixture]
public sealed class SlimeSpawnTest
{
    [Test]
    public async Task CrateKeepsSlimesFromBothSpawnPaths()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var containers = entities.System<SharedContainerSystem>();
        var map = await pair.CreateTestMap();
        EntityUid crate = default;

        await server.WaitPost(() => crate = entities.SpawnAttachedTo("CrateNPCXenobioSlime", map.GridCoords));
        await server.WaitRunTicks(2);
        await server.WaitAssertion(() =>
        {
            AssertContents(2);
            Assert.That(entities.TrySpawnInContainer("MobSlimeXenobioBabyBlue", crate, "entity_storage", out _), Is.True);
        });
        await server.WaitRunTicks(2);
        await server.WaitAssertion(() => AssertContents(3));
        await pair.CleanReturnAsync();

        void AssertContents(int expected)
        {
            var contents = containers.GetContainer(crate, "entity_storage").ContainedEntities;
            Assert.That(contents.Count, Is.EqualTo(expected));
            Assert.That(contents.All(uid => entities.HasComponent<SlimeComponent>(uid)), Is.True);
            Assert.That(entities.Count<SlimeComponent>(), Is.EqualTo(expected));
            Assert.That(entities.Count<PendingSlimeSpawnComponent>(), Is.Zero);
        }
    }

    [Test]
    public async Task PreviewDoesNotSpawnSlimes()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        await server.WaitAssertion(() =>
        {
            var crate = entities.Spawn("CrateNPCXenobioSlime", MapCoordinates.Nullspace);
            Assert.That(entities.TrySpawnInContainer("MobSlimeXenobioBabyGrey", crate, "entity_storage", out _), Is.True);
            Assert.That(entities.Count<SlimeComponent>(), Is.Zero);
            entities.DeleteEntity(crate);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task GridMarkerSpawnsOneSlimeAndKeepsBreedWhenGrowing()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var loc = server.ResolveDependency<ILocalizationManager>();
        var timing = server.ResolveDependency<IGameTiming>();
        var map = await pair.CreateTestMap();
        EntityUid slime = default;
        TimeSpan interval = default;

        await server.WaitPost(() => entities.SpawnAttachedTo("MobSlimeXenobioBabyPurple", map.GridCoords));
        await server.WaitRunTicks(2);
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.Count<PendingSlimeSpawnComponent>(), Is.Zero);
            var query = entities.AllEntityQueryEnumerator<SlimeComponent>();
            Assert.That(query.MoveNext(out slime, out _), Is.True);
            Assert.That(query.MoveNext(out _, out _), Is.False);
            AssertName("mob-growth-display-baby");
            interval = entities.GetComponent<MobGrowthComponent>(slime).GrowthInterval;
            entities.System<HungerSystem>().SetHunger(slime, 100);
        });

        await server.WaitRunTicks((int) Math.Ceiling(interval / timing.TickPeriod) + 2);
        await server.WaitAssertion(() => AssertName("mob-growth-display-adult"));
        await pair.CleanReturnAsync();

        void AssertName(string stage)
        {
            var baseName = loc.GetString("mob-growth-name",
                ("stage", loc.GetString(stage)),
                ("name", loc.GetString("xenobio-breed-purple")));
            var identifier = entities.GetComponent<NameIdentifierComponent>(slime).FullIdentifier;
            var expected = loc.GetString("name-identifier-format-append", ("baseName", baseName), ("identifier", identifier));
            Assert.That(entities.GetComponent<MetaDataComponent>(slime).EntityName, Is.EqualTo(expected));
        }
    }
}
