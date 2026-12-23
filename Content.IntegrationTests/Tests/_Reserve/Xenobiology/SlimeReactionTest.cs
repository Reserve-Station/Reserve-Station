// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Goobstation.Shared.EatToGrow;
using Content.Goobstation.Shared.Xenobiology.Components;
using Content.Server.Atmos.EntitySystems;
using Content.Shared.Atmos;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Chemistry;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reaction;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Damage.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;
using Robust.Shared.GameObjects;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._Reserve.Xenobiology;

[TestFixture]
public sealed class SlimeReactionTest
{
    [Test]
    public async Task ExtractKeepsChemicalProductAndDelaysFoam()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var reactions = entities.System<ReactiveSystem>();
        var solutions = entities.System<SharedSolutionContainerSystem>();
        var timing = server.ResolveDependency<IGameTiming>();
        var map = await pair.CreateTestMap();
        EntityUid purple = default;
        EntityUid silver = default;

        await server.WaitPost(() =>
        {
            purple = entities.SpawnAttachedTo("PurpleSlimeExtract", map.GridCoords);
            silver = entities.SpawnAttachedTo("SilverSlimeExtract", map.GridCoords);
            reactions.ReactionEntity(purple, ReactionMethod.Injection, new ReagentQuantity("Plasma", 1));
            reactions.ReactionEntity(silver, ReactionMethod.Touch, new ReagentQuantity("Water", 1));
        });
        await server.WaitRunTicks(2);
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.EntityExists(silver), Is.True);
            Assert.That(entities.HasComponent<ReactiveComponent>(silver), Is.False);
            Assert.That(entities.HasComponent<ReactiveComponent>(purple), Is.False);
            Assert.That(solutions.TryGetSolution(purple, "extract", out _, out var product), Is.True);
            Assert.That(product!.GetTotalPrototypeQuantity("XenobioJellyPurple").Float(), Is.EqualTo(1));
        });
        await server.WaitRunTicks((int) Math.Ceiling(TimeSpan.FromSeconds(5) / timing.TickPeriod) + 2);
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.EntityExists(silver), Is.False);
            Assert.That(entities.EntityExists(purple), Is.True);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task GreyExtractProducesThreePortionsAndOneAllowsMitosis()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var timing = server.ResolveDependency<IGameTiming>();
        var map = await pair.CreateTestMap();
        EntityUid grey = default;
        EntityUid parent = default;

        await server.WaitPost(() =>
        {
            var moles = new float[Atmospherics.AdjustedNumberOfGases];
            moles[(int) Gas.Oxygen] = 21.824779f;
            moles[(int) Gas.Nitrogen] = 82.10312f;
            entities.System<AtmosphereSystem>().SetMapAtmosphere(map.MapUid, false, new GasMixture(moles, Atmospherics.T20C));

            grey = entities.SpawnAttachedTo("GreySlimeExtract", map.GridCoords);
            entities.System<ReactiveSystem>().ReactionEntity(grey, ReactionMethod.Injection, new ReagentQuantity("Blood", 1));
            entities.SpawnAttachedTo("MobSlimeXenobioBabyGrey", map.GridCoords);
        });
        await server.WaitRunTicks(2);
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.EntityExists(grey), Is.False);
            var slimes = entities.AllEntityQueryEnumerator<SlimeComponent>();
            Assert.That(slimes.MoveNext(out parent, out var slime), Is.True);
            Assert.That(entities.HasComponent<EatToGrowComponent>(parent), Is.True);
            // Use the standard threshold without the spawn marker's random modifier.
            slime.MitosisHunger = 125f;
            var stomach = entities.System<SharedBodySystem>().GetBodyOrganEntityComps<StomachComponent>(parent).Single();
            var solutions = entities.System<SharedSolutionContainerSystem>();
            var portions = entities.AllEntityQueryEnumerator<MetaDataComponent>();
            var count = 0;
            while (portions.MoveNext(out var uid, out var meta))
            {
                if (meta.EntityPrototype?.ID != "Nutrislime")
                    continue;

                entities.QueueDeleteEntity(uid);
                if (++count != 1)
                    continue;

                Assert.That(solutions.TryGetSolution(uid, "food", out _, out var food), Is.True);
                Assert.That(entities.System<StomachSystem>().TryTransferSolution(stomach.Owner, food!.Clone()), Is.True);
            }
            Assert.That(count, Is.EqualTo(3));
        });
        await server.WaitRunTicks((int) Math.Ceiling(TimeSpan.FromSeconds(60) / timing.TickPeriod));
        await server.WaitAssertion(() =>
        {
            if (entities.EntityExists(parent))
            {
                var stage = entities.GetComponent<MobGrowthComponent>(parent).CurrentStage;
                var dead = entities.System<MobStateSystem>().IsDead(parent);
                var hunger = entities.System<HungerSystem>().GetHunger(entities.GetComponent<HungerComponent>(parent));
                var damage = entities.GetComponent<DamageableComponent>(parent).Damage.DamageDict;
                Assert.Fail($"No mitosis. Stage {stage}, dead {dead}, hunger {hunger}, damage {string.Join(", ", damage.Where(x => x.Value > 0))}");
            }
            Assert.That(entities.Count<SlimeComponent>(), Is.Positive);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task SlimeBoostersRespectLimits()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var solutions = entities.System<SharedSolutionContainerSystem>();
        var timing = server.ResolveDependency<IGameTiming>();
        var map = await pair.CreateTestMap();
        EntityUid slime = default;

        await server.WaitAssertion(() =>
        {
            entities.SpawnAttachedTo("MobSlimeXenobioBabyGrey", map.GridCoords);
            var slimes = entities.AllEntityQueryEnumerator<SlimeComponent>();
            Assert.That(slimes.MoveNext(out slime, out _), Is.True);
            Assert.That(solutions.TryGetSolution(slime, BloodstreamComponent.DefaultBloodSolutionName, out var blood), Is.True);
            Assert.That(solutions.TryAddReagent(blood!.Value, "XenobioJellyPurple", 10), Is.True);
            Assert.That(solutions.TryAddReagent(blood.Value, "XenobioJellyCerulean", 10), Is.True);
        });
        await server.WaitRunTicks((int) Math.Ceiling(TimeSpan.FromSeconds(12) / timing.TickPeriod));
        await server.WaitAssertion(() =>
        {
            var component = entities.GetComponent<SlimeComponent>(slime);
            Assert.That(component.ExtractsProduced, Is.EqualTo(8));
            Assert.That(component.MaxOffspring, Is.EqualTo(6));
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task MitosisDistributesUndigestedFoodAndDissolvedReagents()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var solutions = entities.System<SharedSolutionContainerSystem>();
        var body = entities.System<SharedBodySystem>();
        var hunger = entities.System<HungerSystem>();
        var map = await pair.CreateTestMap();
        EntityUid parent = default;

        await server.WaitAssertion(() =>
        {
            entities.SpawnAttachedTo("MobSlimeXenobioBabyGrey", map.GridCoords);
            var slimes = entities.AllEntityQueryEnumerator<SlimeComponent>();
            Assert.That(slimes.MoveNext(out parent, out var slime), Is.True);
            slime.MutationChance = 0;
            slime.MitosisHunger = 125;
            slime.NextUpdateTime = TimeSpan.Zero;
            var growth = entities.GetComponent<MobGrowthComponent>(parent);
            growth.CurrentStage = "adult";
            hunger.SetHunger(parent, 140);

            var stomach = body.GetBodyOrganEntityComps<StomachComponent>(parent).Single();
            const string nutriment = "Nutriment";
            Assert.That(entities.System<StomachSystem>().TryTransferSolution(stomach.Owner, new Solution(nutriment, 12)), Is.True);
            Assert.That(solutions.TryGetSolution(parent, BloodstreamComponent.DefaultBloodSolutionName, out var blood), Is.True);
            Assert.That(solutions.TryAddReagent(blood!.Value, "Sugar", 12), Is.True);
        });

        await server.WaitRunTicks(2);
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.EntityExists(parent), Is.False);
            var count = entities.Count<SlimeComponent>();
            Assert.That(count, Is.InRange(1, 4));
            var slimes = entities.AllEntityQueryEnumerator<SlimeComponent>();
            while (slimes.MoveNext(out var child, out _))
            {
                var stomach = body.GetBodyOrganEntityComps<StomachComponent>(child).Single();
                Assert.That(solutions.TryGetSolution(stomach.Owner, StomachSystem.DefaultSolutionName, out _, out var food), Is.True);
                Assert.That(solutions.TryGetSolution(child, BloodstreamComponent.DefaultBloodSolutionName, out _, out var blood), Is.True);
                Assert.That(food!.GetTotalPrototypeQuantity("Nutriment").Float(), Is.EqualTo(12f / count));
                Assert.That(blood!.GetTotalPrototypeQuantity("Sugar").Float(), Is.EqualTo(12f / count));
                Assert.That(blood.GetTotalPrototypeQuantity("Slime").Float(), Is.EqualTo(100));
            }
        });
        await pair.CleanReturnAsync();
    }
}
