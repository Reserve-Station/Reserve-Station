using System.Linq;
using Content.Server._Shitmed.Medical.Surgery;
using Content.Server._Shitmed.Medical.Trauma;
using Content.Server.Body.Systems;
using Content.Shared._Reserve.Medical;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Components;
using Content.Shared.Body.Components;
using Content.Shared.Body.Part;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class PlasmamanBloodlessSurgeryTest
{
    [TestPrototypes]
    private const string Prototypes = """
        - type: entity
          id: TestPlasmamanScopeZeroBleedHuman
          parent: MobHuman
          components:
          - type: Bloodstream
            maxBleedAmount: 0
        """;

    [TestCase("MobPlasmaman", false, false)]
    [TestCase("MobHuman", true, false)]
    [TestCase("TestPlasmamanScopeZeroBleedHuman", true, true)]
    public async Task BloodLossSourcesRespectImmunity(string prototype, bool canBleed, bool zeroBleedLimit)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var blood = entities.System<BloodstreamSystem>();
        var trauma = entities.System<TraumaSystem>();
        var surgery = entities.System<SurgerySystem>();
        var map = await pair.CreateTestMap();
        EntityUid patient = default;

        await server.WaitAssertion(() =>
        {
            patient = entities.SpawnEntity(prototype, map.GridCoords);
            var bloodstream = entities.GetComponent<BloodstreamComponent>(patient);

            Assert.That(bloodstream.MaxBleedAmount > 0, Is.EqualTo(canBleed && !zeroBleedLimit));
            Assert.That(entities.HasComponent<PlasmamanBloodlessComponent>(patient), Is.EqualTo(!canBleed));
            var chest = body.GetBodyChildrenOfType(patient, BodyPartType.Chest).Single().Id;
            var doctor = entities.SpawnEntity("MobHuman", map.GridCoords);
            var incision = surgery.GetSingleton("SurgeryOpenIncision");
            Assert.That(incision, Is.Not.Null);

            var damage = new DamageSpecifier { DamageDict = { ["Bloodloss"] = 10f } };
            var ev = new SurgeryStepDamageEvent(doctor, patient, chest, incision!.Value, damage, 0.5f);
            entities.EventBus.RaiseLocalEvent(patient, ref ev);
            var taken = entities.GetComponent<DamageableComponent>(patient).Damage.DamageDict;
            Assert.That(taken.TryGetValue("Bloodloss", out var amount) && amount > FixedPoint2.Zero,
                Is.EqualTo(canBleed));
            Assert.That(damage.DamageDict["Bloodloss"], Is.EqualTo(FixedPoint2.New(10)));

            Assert.That(trauma.TryInflictTrauma((chest, entities.GetComponent<WoundableComponent>(chest)), "Shrapnel", 15f), Is.True);
            Assert.That(trauma.HasWoundableTrauma(chest, "Shrapnel"), Is.True);
            Assert.That(entities.HasComponent<ConstantBleedComponent>(patient), Is.EqualTo(canBleed));

            var before = blood.GetBloodLevel(patient);
            Assert.That(blood.TryModifyBleedAmount(patient, 2f), Is.EqualTo(canBleed));
            Assert.That(blood.TryBleedOut(patient, 2f), Is.EqualTo(canBleed));
            if (canBleed)
                Assert.That(blood.GetBloodLevel(patient), Is.LessThan(before));
            else
                Assert.That(blood.GetBloodLevel(patient), Is.EqualTo(before));
        });

        await server.WaitRunTicks(120);

        if (!canBleed)
        {
            await server.WaitAssertion(() =>
            {
                var bloodstream = entities.GetComponent<BloodstreamComponent>(patient);
                Assert.That(bloodstream.BleedAmount, Is.Zero);
                Assert.That(bloodstream.BleedAmountFromWounds, Is.Zero);
                Assert.That(bloodstream.BleedAmountNotFromWounds, Is.Zero);
                Assert.That(entities.HasComponent<ConstantBleedComponent>(patient), Is.False);
            });
        }

        await pair.CleanReturnAsync();
    }

    [TestCase("MobPlasmaman", false)]
    [TestCase("MobXenomorphDrone", true)]
    public async Task StrongHitOnlySuppressesInstantBloodLossForPlasmaman(string prototype, bool spillsBlood)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var blood = entities.System<BloodstreamSystem>();
        var damage = entities.System<DamageableSystem>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var patient = entities.SpawnEntity(prototype, map.GridCoords);
            var bloodstream = entities.GetComponent<BloodstreamComponent>(patient);
            Assert.That(bloodstream.MaxBleedAmount, Is.Zero);
            Assert.That(entities.HasComponent<PlasmamanBloodlessComponent>(patient), Is.EqualTo(!spillsBlood));
            var before = blood.GetBloodLevel(patient);

            // A 120 Slash hit produces at least 25 bloodloss before the fixed instant-spill roll.
            var hit = new DamageSpecifier { DamageDict = { ["Slash"] = 120f } };
            Assert.That(damage.TryChangeDamage(patient, hit, ignoreResistances: true), Is.True);
            var after = blood.GetBloodLevel(patient);
            if (spillsBlood)
                Assert.That(after, Is.LessThan(before));
            else
                Assert.That(after, Is.EqualTo(before));
        });

        await pair.CleanReturnAsync();
    }

    [TestCase("MobPlasmaman", "ClothingUniformEnvirosuit", "ClothingHandsGlovesEnvirogloves", "ClothingHeadEnvirohelm")]
    [TestCase("MobPlasmaman", "ClothingUniformEnvirosuitBlueshield", "ClothingHandsGlovesEnviroglovesCombat", "ClothingHeadEnvirohelmBlueshield")]
    [TestCase("MobHuman", "ClothingUniformEnvirosuit", "ClothingHandsGlovesEnvirogloves", "ClothingHeadEnvirohelm")]
    [TestCase("MobHuman", "ClothingUniformEnvirosuitBlueshield", "ClothingHandsGlovesEnviroglovesCombat", "ClothingHeadEnvirohelmBlueshield")]
    public async Task EnviroClothingAllowsSurgeryButArmorStillBlocks(string species, string suit, string gloves, string helmet)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var inventory = entities.System<InventorySystem>();
        var hands = entities.System<SharedHandsSystem>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var patient = entities.SpawnEntity(species, map.GridCoords);
            var doctor = entities.SpawnEntity("MobHuman", map.GridCoords);
            var scalpel = entities.SpawnEntity("Scalpel", map.GridCoords);
            Assert.That(hands.TryPickup(doctor, scalpel), Is.True);
            foreach (var (prototype, slot) in new[]
            {
                (suit, "jumpsuit"),
                (gloves, "gloves"),
                (helmet, "head")
            })
            {
                var item = entities.SpawnEntity(prototype, map.GridCoords);
                Assert.That(inventory.TryEquip(patient, item, slot), Is.True);
            }

            var step = surgery.GetSingleton("SurgeryStepOpenIncisionScalpel");
            Assert.That(step, Is.Not.Null);
            foreach (var part in body.GetBodyChildren(patient))
            {
                Assert.That(surgery.CanPerformStepWithHeld(doctor, patient, part.Id, step!.Value, false, out _),
                    Is.True, part.Component.PartType.ToString());
            }

            var armor = entities.SpawnEntity("ClothingOuterArmorBasic", map.GridCoords);
            Assert.That(inventory.TryEquip(patient, armor, "outerClothing", force: true), Is.True);
            var chest = body.GetBodyChildrenOfType(patient, BodyPartType.Chest).Single().Id;
            Assert.That(surgery.CanPerformStepWithHeld(doctor, patient, chest, step!.Value, false, out _), Is.False);
        });

        await pair.CleanReturnAsync();
    }
}
