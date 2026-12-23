using System.Collections.Generic;
using System.Linq;
using Content.Server.Atmos.Components;
using Content.Server.Body.Systems;
using Content.Shared._Shitmed.Body.Components;
using Content.Shared.Body.Part;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Nutrition.EntitySystems;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class PlasmamanDigestionTest
{
    private static readonly EntProtoId PlasmaSheet = "SheetPlasma1";

    [Test]
    public async Task IngestedPlasmaHealsAfterDigestionWithoutMetabolizingBlood()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var ingestion = entities.System<IngestionSystem>();
        var hands = entities.System<SharedHandsSystem>();
        var solutions = entities.System<SharedSolutionContainerSystem>();
        var damage = entities.System<DamageableSystem>();
        var map = await pair.CreateTestMap();
        EntityUid sheetEater = default, drinker = default, control = default;
        EntityUid sheet = default;

        FixedPoint2 Amount(EntityUid uid, string type) =>
            entities.GetComponent<DamageableComponent>(uid).Damage.DamageDict.GetValueOrDefault(type);

        EntityUid MakePlasmaman(bool transplant)
        {
            var uid = entities.SpawnAtPosition("MobPlasmaman", map.GridCoords);
            entities.EnsureComponent<BreathingImmunityComponent>(uid);
            entities.EnsureComponent<PressureImmunityComponent>(uid);
            if (transplant)
            {
                var chest = body.GetBodyChildrenOfType(uid, BodyPartType.Chest).Single().Id;
                var heart = body.GetBodyOrgans(uid).Single(x => x.Component.SlotId == "heart").Id;
                Assert.That(body.TryRemoveOrgan(heart), Is.True);
                Assert.That(body.InsertOrgan(chest, entities.SpawnAtPosition("OrganGoliathHeart", map.GridCoords), "heart"), Is.True);
            }

            damage.TryChangeDamage(uid, new DamageSpecifier { DamageDict = { ["Heat"] = 20 } }, ignoreResistances: true);
            return uid;
        }

        await server.WaitAssertion(() =>
        {
            sheetEater = MakePlasmaman(false);
            drinker = MakePlasmaman(true);
            control = MakePlasmaman(true);
            var human = entities.SpawnAtPosition("MobHuman", map.GridCoords);
            sheet = entities.SpawnAtPosition(PlasmaSheet, map.GridCoords);
            Assert.That(ingestion.CanIngest(human, sheet), Is.False);
            Assert.That(hands.TryPickup(sheetEater, sheet), Is.True);
            Assert.That(ingestion.TryIngest(sheetEater, sheet), Is.True);

            var glass = entities.SpawnAtPosition("DrinkGlass", map.GridCoords);
            Assert.That(solutions.TryGetSolution(glass, "drink", out var glassSolution), Is.True);
            Assert.That(solutions.TryAddReagent(glassSolution!.Value, "Plasma", 10, out _), Is.True);
            Assert.That(hands.TryPickup(drinker, glass), Is.True);
            Assert.That(ingestion.TryIngest(drinker, glass), Is.True);
        });

        var previousHealing = FixedPoint2.Zero;
        var healingSteps = 0;
        for (var i = 0; i < 30; i++)
        {
            await server.WaitRunTicks(120);
            await server.WaitAssertion(() =>
            {
                var healing = Amount(control, "Heat") - Amount(sheetEater, "Heat");
                if (healing > previousHealing)
                    healingSteps++;
                previousHealing = healing;
            });
        }

        Assert.That(healingSteps, Is.GreaterThan(1), "A full sheet should be digested in smaller doses.");
        await server.WaitAssertion(() =>
        {
            TestContext.Out.WriteLine($"Heat: sheet={Amount(sheetEater, "Heat")}; drink and goliath heart={Amount(drinker, "Heat")}; control={Amount(control, "Heat")}; poison: sheet={Amount(sheetEater, "Poison")}; drink={Amount(drinker, "Poison")}; control={Amount(control, "Poison")}.");
            Assert.That(entities.EntityExists(sheet), Is.False, "The sheet should be consumed.");
            Assert.That(Amount(control, "Heat"), Is.GreaterThan(FixedPoint2.Zero));
            Assert.That(Amount(sheetEater, "Heat"), Is.LessThan(Amount(control, "Heat")));
            Assert.That(Amount(drinker, "Heat"), Is.LessThan(Amount(control, "Heat")));
            foreach (var patient in new[] { sheetEater, drinker, control })
                Assert.That(Amount(patient, "Poison"), Is.EqualTo(FixedPoint2.Zero));
        });

        await pair.CleanReturnAsync();
    }
}
