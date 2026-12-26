using System.Linq;
using Content.Server._Shitmed.Medical.Surgery;
using Content.Server.Body.Systems;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._Shitmed.Medical.Surgery.Conditions;
using Content.Shared._Shitmed.Medical.Surgery.Steps;
using Content.Shared._Shitmed.Medical.Surgery.Steps.Parts;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Components;
using Content.Shared.Body.Organ;
using Content.Shared.Body.Part;
using Content.Shared.FixedPoint;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class TransplantedOrganSurgeryTest
{
    [TestCase("MobPlasmaman")]
    [TestCase("MobHuman")]
    public async Task OrganHealingUsesRecipientIntegrityAndOperatedPart(string prototype)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var trauma = entities.System<TraumaSystem>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var patient = entities.SpawnAttachedTo(prototype, map.GridCoords);
            var doctor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var donor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var chest = body.GetBodyChildrenOfType(patient, BodyPartType.Chest).Single().Id;
            var donorChest = body.GetBodyChildrenOfType(donor, BodyPartType.Chest).Single().Id;
            var groin = body.GetBodyChildrenOfType(patient, BodyPartType.Groin).Single().Id;
            var heal = surgery.GetSingleton("SurgeryHealOrgans")!.Value;
            var healStep = surgery.GetSingleton("SurgeryStepHealOrgans")!.Value;
            var insertHeart = surgery.GetSingleton("SurgeryInsertHeart")!.Value;
            var insertLungs = surgery.GetSingleton("SurgeryInsertLungs")!.Value;
            var heartStep = surgery.GetSingleton("SurgeryStepInsertHeart")!.Value;
            var lungStep = surgery.GetSingleton("SurgeryStepInsertLungs")!.Value;
            var seal = surgery.GetSingleton("SurgeryStepSealOrganWound")!.Value;

            Assert.That(IsValid(entities, heal, patient, chest), Is.False);
            foreach (var o in body.GetPartOrgans(chest).ToArray())
                Assert.That(body.TryRemoveOrgan(o.Id), Is.True);
            foreach (var o in body.GetPartOrgans(donorChest).ToArray())
                Assert.That(body.TryRemoveOrgan(o.Id), Is.True);

            var heart = entities.SpawnAttachedTo("OrganGoliathHeart", map.GridCoords);
            var lungs = entities.SpawnAttachedTo("OrganHumanLungs", map.GridCoords);
            Assert.That(body.InsertOrgan(donorChest, heart, "heart"), Is.True);
            Assert.That(trauma.TryInflictTrauma((donorChest, entities.GetComponent<WoundableComponent>(donorChest)), "OrganDamage", 45), Is.True);
            var heartComp = entities.GetComponent<OrganComponent>(heart);
            var lungComp = entities.GetComponent<OrganComponent>(lungs);
            Assert.That(heartComp.OrganIntegrity, Is.EqualTo(FixedPoint2.New(25)));
            Assert.That(trauma.TryCreateOrganDamageModifier(lungs, 15, lungs, "TestDamage"), Is.True);
            Assert.That(body.TryRemoveOrgan(heart), Is.True);

            RunStep(entities, doctor, patient, chest, heart, insertHeart, heartStep);
            RunStep(entities, doctor, patient, chest, doctor, insertHeart, seal);
            RunStep(entities, doctor, patient, chest, lungs, insertLungs, lungStep);
            RunStep(entities, doctor, patient, chest, doctor, insertLungs, seal);
            Assert.That(heartComp.Body, Is.EqualTo(patient));
            Assert.That(lungComp.Body, Is.EqualTo(patient));
            Assert.That(entities.HasComponent<OrganReattachedComponent>(heart), Is.False);
            Assert.That(entities.HasComponent<OrganReattachedComponent>(lungs), Is.False);
            Assert.That(heartComp.OrganIntegrity, Is.EqualTo(FixedPoint2.New(25)));
            Assert.That(lungComp.OrganIntegrity, Is.EqualTo(FixedPoint2.New(105)));
            Assert.That(trauma.HasWoundableTrauma(chest, "OrganDamage"), Is.False);
            Assert.That(IsValid(entities, heal, patient, chest), Is.True);
            Assert.That(IsComplete(entities, healStep, patient, chest, heal), Is.False);
            Assert.That(IsValid(entities, heal, donor, donorChest), Is.False);

            var liver = body.GetPartOrgans(groin).Single(o => o.Component.SlotId == "liver");
            var liverCap = liver.Component.IntegrityCap;
            Assert.That(trauma.TryCreateOrganDamageModifier(liver.Id, 20, liver.Id, "TestDamage"), Is.True);
            var before = heartComp.OrganIntegrity + lungComp.OrganIntegrity;

            RunStep(entities, doctor, patient, chest, doctor, heal, healStep);
            Assert.That(heartComp.OrganIntegrity + lungComp.OrganIntegrity - before, Is.EqualTo(FixedPoint2.New(30)));
            Assert.That(liver.Component.OrganIntegrity, Is.EqualTo(liverCap - 20));
            Assert.That(IsValid(entities, heal, patient, chest), Is.True);
            Assert.That(IsComplete(entities, healStep, patient, chest, heal), Is.False);

            RunStep(entities, doctor, patient, chest, doctor, heal, healStep);
            Assert.That(heartComp.OrganIntegrity, Is.EqualTo(heartComp.IntegrityCap));
            Assert.That(lungComp.OrganIntegrity, Is.EqualTo(lungComp.IntegrityCap));
            Assert.That(heartComp.IntegrityModifiers, Is.Empty);
            Assert.That(lungComp.IntegrityModifiers, Is.Empty);
            Assert.That(liver.Component.OrganIntegrity, Is.EqualTo(liverCap - 20));
            Assert.That(IsComplete(entities, healStep, patient, chest, heal), Is.True);
            Assert.That(IsValid(entities, heal, patient, chest), Is.False);
            Assert.That(IsValid(entities, heal, patient, groin), Is.True);

            RunStep(entities, doctor, patient, groin, doctor, heal, healStep);
            Assert.That(liver.Component.OrganIntegrity, Is.EqualTo(liverCap));
            Assert.That(IsValid(entities, heal, patient, groin), Is.False);
        });

        await pair.CleanReturnAsync();
    }

    private static bool IsValid(IEntityManager entities, EntityUid surgery, EntityUid patient, EntityUid part)
    {
        var ev = new SurgeryValidEvent(patient, part);
        entities.EventBus.RaiseLocalEvent(surgery, ref ev);
        return !ev.Cancelled;
    }

    private static bool IsComplete(IEntityManager entities, EntityUid step, EntityUid patient, EntityUid part, EntityUid surgery)
    {
        var ev = new SurgeryStepCompleteCheckEvent(patient, part, surgery);
        entities.EventBus.RaiseLocalEvent(step, ref ev);
        return !ev.Cancelled;
    }

    private static void RunStep(IEntityManager entities, EntityUid doctor, EntityUid patient, EntityUid part, EntityUid tool, EntityUid surgery, EntityUid step)
    {
        var ev = new SurgeryStepEvent(doctor, patient, part, tool, surgery, step, false);
        entities.EventBus.RaiseLocalEvent(step, ref ev);
    }
}
