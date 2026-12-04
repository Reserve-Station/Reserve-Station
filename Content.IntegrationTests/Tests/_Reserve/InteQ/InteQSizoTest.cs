using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Utility;
using Content.Shared.Ghost.Roles.Components;
using System.Collections.Generic;

namespace Content.IntegrationTests.Tests._Reserve.InteQ;

[TestFixture]
public sealed class InteQSizoTest
{
    [TestCase("/Maps/_Reserve/InteQ/InteQ_Sizo.yml")]
    public async Task BaseLoadsWithFourGhostRoles(string path)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.ResolveDependency<IEntityManager>();
        var loader = entities.System<MapLoaderSystem>();
        var maps = entities.System<SharedMapSystem>();

        await server.WaitPost(() =>
        {
            maps.CreateMap(out var mapId);
            try
            {
                Assert.That(loader.TryLoadGrid(mapId, new ResPath(path), out var grid), Is.True);

                var expected = new Dictionary<string, int>
                {
                    ["SpawnPointInteQVanguardLeaderSizo37"] = 1,
                    ["SpawnPointInteQVanguardMedicSizo37"] = 1,
                    ["SpawnPointInteQVanguardSoldierSizo37"] = 2,
                };
                var query = entities.EntityQueryEnumerator<GhostRoleMobSpawnerComponent, MetaDataComponent, TransformComponent>();
                while (query.MoveNext(out _, out _, out var meta, out var transform))
                {
                    if (transform.MapID != mapId || meta.EntityPrototype is not { } prototype)
                        continue;

                    if (expected.ContainsKey(prototype.ID))
                        expected[prototype.ID]--;
                }
                Assert.That(expected.Values, Is.All.EqualTo(0));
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
