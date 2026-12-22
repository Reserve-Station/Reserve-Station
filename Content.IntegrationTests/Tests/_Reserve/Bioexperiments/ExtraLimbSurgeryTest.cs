using System.Linq;
using Content.Server._Shitmed.Medical.Surgery;
using Content.Server.Body.Systems;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._Shitmed.Medical.Surgery.Conditions;
using Content.Shared._Shitmed.Medical.Surgery.Steps;
using Content.Shared._Shitmed.Medical.Surgery.Steps.Parts;
using Content.Shared.Body.Part;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Humanoid;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Reserve.Bioexperiments;

/// <summary>
/// Limb attach surgery should also fill extra slots, like the lower arms of SCAV-2.
/// </summary>
[TestFixture]
public sealed class ExtraLimbSurgeryTest
{
    [TestCase("MobOrangeExperiment", "left arm lower", "left hand lower", 4)]
    [TestCase("MobHuman", "left arm", "left hand", 2)]
    public async Task AttachSurgeryFillsFreeSlot(string prototype, string armSlot, string handSlot, int handCount)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var xform = entities.System<SharedTransformSystem>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var patient = entities.SpawnEntity(prototype, map.GridCoords);
            var doctor = entities.SpawnEntity("MobHuman", map.GridCoords);
            var chest = body.GetBodyChildrenOfType(patient, BodyPartType.Chest).Single().Id;
            var arm = GetPartInSlot(body, patient, BodyPartType.Arm, armSlot);
            var hand = GetPartInSlot(body, patient, BodyPartType.Hand, handSlot);
            var otherArms = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left)
                .Select(p => p.Id)
                .Where(p => p != arm)
                .ToList();

            var attachArm = surgery.GetSingleton("SurgeryAttachLeftArm")!.Value;
            var attachHand = surgery.GetSingleton("SurgeryAttachLeftHand")!.Value;
            var insert = surgery.GetSingleton("SurgeryStepInsertFeature")!.Value;
            var seal = surgery.GetSingleton("SurgeryStepSealWounds")!.Value;

            Assert.That(IsValid(entities, attachArm, patient, chest), Is.False, "attach offered with all arms present");

            xform.AttachToGridOrMap(arm);
            Assert.That(entities.GetComponent<BodyPartComponent>(arm).Body, Is.Null);
            Assert.That(IsValid(entities, attachArm, patient, chest), Is.True, "attach not offered for the missing arm");
            Assert.That(IsComplete(entities, insert, patient, chest, attachArm), Is.False, "insert step done before inserting");

            RunStep(entities, doctor, patient, chest, arm, attachArm, insert);
            Assert.That(entities.GetComponent<BodyPartComponent>(arm).ParentSlot?.Id, Is.EqualTo(armSlot));
            Assert.That(IsValid(entities, attachArm, patient, chest), Is.True, "surgery ended before sealing");
            Assert.That(IsComplete(entities, insert, patient, chest, attachArm), Is.True, "insert step not done after inserting");

            RunStep(entities, doctor, patient, chest, doctor, attachArm, seal);
            Assert.That(entities.HasComponent<BodyPartReattachedComponent>(arm), Is.False);
            Assert.That(IsValid(entities, attachArm, patient, chest), Is.False, "attach still offered after sealing");
            foreach (var other in otherArms)
            {
                Assert.That(entities.GetComponent<BodyPartComponent>(other).Body, Is.EqualTo(patient));
            }

            // The arm came back with its hand, so take the hand off and sew it back on.
            xform.AttachToGridOrMap(hand);
            Assert.That(IsValid(entities, attachHand, patient, arm), Is.True, "hand attach not offered");
            Assert.That(IsComplete(entities, insert, patient, arm, attachHand), Is.False, "hand insert step done before inserting");

            RunStep(entities, doctor, patient, arm, hand, attachHand, insert);
            RunStep(entities, doctor, patient, arm, doctor, attachHand, seal);
            Assert.That(entities.GetComponent<BodyPartComponent>(hand).ParentSlot?.Id, Is.EqualTo(handSlot));
            Assert.That(entities.HasComponent<BodyPartReattachedComponent>(hand), Is.False);
            Assert.That(entities.GetComponent<HandsComponent>(patient).Count, Is.EqualTo(handCount));
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task LowerLimbsKeepTheirSlotsAndMarkings()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var hands = entities.System<SharedHandsSystem>();
        var xform = entities.System<SharedTransformSystem>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var patient = entities.SpawnEntity("MobOrangeExperiment", map.GridCoords);
            var doctor = entities.SpawnEntity("MobHuman", map.GridCoords);
            var chest = body.GetBodyChildrenOfType(patient, BodyPartType.Chest).Single().Id;
            var upperArm = GetPartInSlot(body, patient, BodyPartType.Arm, "left arm");
            var lowerArm = GetPartInSlot(body, patient, BodyPartType.Arm, "left arm lower");
            var attachArm = surgery.GetSingleton("SurgeryAttachLeftArm")!.Value;
            var insert = surgery.GetSingleton("SurgeryStepInsertFeature")!.Value;
            var seal = surgery.GetSingleton("SurgeryStepSealWounds")!.Value;

            Assert.That(HasMarking(entities, patient, "OrangeExperimentLowLeftArm"), Is.True);
            Assert.That(HasMarking(entities, patient, "OrangeExperimentLowLeftHand"), Is.True);

            // Losing the lower arm takes its markings, but leaves the rest.
            xform.AttachToGridOrMap(lowerArm);
            Assert.That(HasMarking(entities, patient, "OrangeExperimentLowLeftArm"), Is.False);
            Assert.That(HasMarking(entities, patient, "OrangeExperimentLowLeftHand"), Is.False);
            Assert.That(HasMarking(entities, patient, "OrangeExperimentLowRightArm"), Is.True);

            // A normal arm doesn't fit the lower slot.
            var humanArm = entities.SpawnEntity("LeftArmHuman", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(doctor, humanArm), Is.True);
            Assert.That(surgery.CanPerformStepWithHeld(doctor, patient, chest, insert, false, out _), Is.False,
                "normal arm accepted into the lower slot");
            entities.DeleteEntity(humanArm);

            // A fresh lower arm from a kit fits, and comes with the default markings.
            var kitArm = entities.SpawnEntity("LowLeftArmOrangeExperiment", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(doctor, kitArm), Is.True);
            Assert.That(surgery.CanPerformStepWithHeld(doctor, patient, chest, insert, false, out _), Is.True,
                "lower arm not accepted into the lower slot");

            RunStep(entities, doctor, patient, chest, kitArm, attachArm, insert);
            RunStep(entities, doctor, patient, chest, doctor, attachArm, seal);
            Assert.That(entities.GetComponent<BodyPartComponent>(kitArm).ParentSlot?.Id, Is.EqualTo("left arm lower"));
            Assert.That(HasMarking(entities, patient, "OrangeExperimentLowLeftArm"), Is.True);

            // Losing the upper arm leaves the lower one drawn, and a lower arm doesn't fit the upper slot.
            xform.AttachToGridOrMap(upperArm);
            Assert.That(HasMarking(entities, patient, "OrangeExperimentLowLeftArm"), Is.True);
            Assert.That(hands.TryPickupAnyHand(doctor, lowerArm), Is.True);
            Assert.That(surgery.CanPerformStepWithHeld(doctor, patient, chest, insert, false, out _), Is.False,
                "lower arm accepted into the upper slot");
        });

        await pair.CleanReturnAsync();
    }

    private static EntityUid GetPartInSlot(BodySystem body, EntityUid patient, BodyPartType type, string slot)
    {
        return body.GetBodyChildrenOfType(patient, type).Single(p => p.Component.ParentSlot?.Id == slot).Id;
    }

    private static bool HasMarking(IEntityManager entities, EntityUid patient, string marking)
    {
        return entities.GetComponent<HumanoidAppearanceComponent>(patient).MarkingSet.Markings.Values
            .Any(list => list.Any(m => m.MarkingId == marking));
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
