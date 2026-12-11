using Content.Shared.Heretic;
using Content.Shared.Heretic.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Heretic;

[TestFixture]
public sealed class HereticPassiveTest
{
    [Test]
    public async Task ValidatePassives()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var protoMan = server.ResolveDependency<IPrototypeManager>();

        await server.WaitAssertion(() =>
        {
            var paths = Enum.GetValues<HereticPath>();
            Assert.Multiple(() =>
            {
                foreach (var path in paths)
                {
                    for (var i = 1; i <= 3; i++)
                    {
                        var id = $"{path}Passive{i}";
                        Assert.That(protoMan.HasIndex<HereticKnowledgePrototype>(id),
                            Is.True,
                            $"Heretic passive {id} does not exist");
                    }
                }
            });
        });

        await pair.CleanReturnAsync();
    }
}
