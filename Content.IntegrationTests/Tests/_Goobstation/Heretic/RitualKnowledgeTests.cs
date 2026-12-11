// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Content.Shared._Reserve.Heretic.Prototypes;
using Content.Shared.Tag;
using Content.Shared.Whitelist;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Goobstation.Heretic;

// Reserve start: Trauma ritual ingredient dataset tests
[TestFixture, TestOf(typeof(RitualIngredientDatasetPrototype))]
public sealed class RitualKnowledgeTests
{
    [Test]
    public async Task ValidateTagsHaveItems()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;

        var protoMan = server.ResolveDependency<IPrototypeManager>();
        var compFactory = server.ResolveDependency<IComponentFactory>();

        await server.WaitAssertion(() =>
        {
            var ingredients = protoMan.EnumeratePrototypes<RitualIngredientDatasetPrototype>()
                .SelectMany(x => x.Ingredients)
                .ToHashSet();

            foreach (var entProto in protoMan.EnumeratePrototypes<EntityPrototype>())
            {
                if (entProto.Abstract)
                    continue;

                ingredients.RemoveWhere(x => CheckBoth(entProto, compFactory, x.Blacklist, x.Whitelist));
                if (ingredients.Count == 0)
                    break;
            }

            Assert.That(ingredients,
                Is.Empty,
                $"The following ritual ingredient tags are not provided by any available entities: {string.Join(", ", ingredients.Select(x => x.Name))}");
        });

        await pair.CleanReturnAsync();
    }

    private static bool CheckBoth(
        EntityPrototype proto,
        IComponentFactory compFactory,
        EntityWhitelist? blacklist,
        EntityWhitelist? whitelist)
    {
        if (blacklist != null && Matches(blacklist, proto, compFactory))
            return false;

        return whitelist == null || Matches(whitelist, proto, compFactory);
    }

    private static bool Matches(EntityWhitelist list, EntityPrototype proto, IComponentFactory compFactory)
    {
        HashSet<string>? tagIds = null;
        if (proto.TryGetComponent<TagComponent>(out var tags, compFactory))
            tagIds = tags.Tags.Select(t => t.Id).ToHashSet();

        if (list.RequireAll)
        {
            var compsOk = list.Components == null || list.Components.All(c => proto.Components.ContainsKey(c));
            var tagsOk = list.Tags == null || (tagIds != null && list.Tags.All(t => tagIds.Contains(t)));
            return compsOk && tagsOk;
        }

        if (list.Components != null && list.Components.Any(c => proto.Components.ContainsKey(c)))
            return true;

        return list.Tags != null && tagIds != null && list.Tags.Any(t => tagIds.Contains(t));
    }
}
// Reserve end