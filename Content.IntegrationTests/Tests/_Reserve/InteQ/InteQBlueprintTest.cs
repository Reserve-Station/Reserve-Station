using System.Linq;
using System.Numerics;
using Content.Server.Lathe;
using Content.Shared.Lathe;
using Content.Shared.Research.Components;
using Content.Shared.Research.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._Reserve.InteQ;

[TestFixture]
public sealed class InteQBlueprintTest
{
    [Test]
    public async Task OriginalBlueprintUnlocksRecipes()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.ResolveDependency<IEntityManager>();
        var maps = entities.System<SharedMapSystem>();
        var blueprintSystem = entities.System<BlueprintSystem>();
        var latheSystem = entities.System<LatheSystem>();
        await server.WaitPost(() =>
        {
            maps.CreateMap(out var mapId);
            try
            {
                var coords = new MapCoordinates(Vector2.Zero, mapId);
                var lathe = entities.SpawnEntity("Autolathe", coords);
                var blueprint = entities.SpawnEntity("BlueprintInteQ", coords);
                var receiver = entities.GetComponent<BlueprintReceiverComponent>(lathe);
                var component = entities.GetComponent<BlueprintComponent>(blueprint);
                var latheComponent = entities.GetComponent<LatheComponent>(lathe);
                var expected = new[]
                {
                    "CaseInteQ", "MagazineBoxPistolInteQ", "MagazineBoxRifleInteQ",
                    "MagazineBoxShotgunInteQ", "ClothingEyesGogglessInteQ", "PlasmaSword",
                    "PlasmaSwordAlt", "ExGrenade", "WhiteholeGrenade", "C4", "EmpGrenade"
                };
                Assert.That(blueprintSystem.GetBlueprintRecipes((lathe, receiver)), Is.Empty);
                Assert.That(blueprintSystem.TryInsertBlueprint((lathe, receiver), (blueprint, component), null), Is.True);
                Assert.That(blueprintSystem.GetBlueprintRecipes((lathe, receiver)).Select(x => x.Id), Is.EquivalentTo(expected));
                Assert.That(latheSystem.GetAvailableRecipes(lathe, latheComponent).Select(x => x.Id), Is.SupersetOf(expected));
            }
            finally
            {
                maps.DeleteMap(mapId);
            }
        });
        await server.WaitRunTicks(1);
        await pair.CleanReturnAsync();
    }
}
