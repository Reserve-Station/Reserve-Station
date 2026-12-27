using System.Linq;
using Content.Server._Shitmed.Medical.Surgery;
using Content.Server.Body.Systems;
using Content.Server.Atmos.Components;
using Content.Shared._Shitmed.Body.Components;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._Shitmed.Medical.Surgery.Conditions;
using Content.Shared._Shitmed.Medical.Surgery.Steps.Parts;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Components;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Components;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Systems;
using Content.Shared.Body.Organ;
using Content.Shared.Body.Part;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Standing;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgeryFullOperationTest
{
    [TestCase("MobHuman", "bone")]
    [TestCase("MobPlasmaman", "bone")]
    [TestCase("MobSlimePerson", "brute")]
    [TestCase("MobHuman", "organ")]
    [TestCase("MobPlasmaman", "organ")]
    [TestCase("MobHuman", "brute")]
    [TestCase("MobHuman", "burn")]
    [TestCase("MobPlasmaman", "brute")]
    [TestCase("MobHuman", "bleed")]
    [TestCase("MobHuman", "heart")]
    [TestCase("MobHuman", "arm")]
    [TestCase("MobPlasmaman", "arm")]
    [TestCase("MobHuman", "stump")]
    [TestCase("MobPlasmaman", "lung")]
    [TestCase("MobSynth", "bone")]
    [TestCase("MobSynth", "brute")]
    [TestCase("MobSynth", "burn")]
    [TestCase("MobSynth", "organ")]
    [TestCase("MobIPC", "brute")]
    [TestCase("MobIPC", "burn")]
    [TestCase("MobIPC", "arm")]
    [TestCase("MobDiona", "brute")]
    [TestCase("MobSkeletonPerson", "bone")]
    [TestCase("MobVox", "organ")]
    public async Task CompleteTimedOperationAndCloseIncision(string species, string scenario)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var trauma = entities.System<TraumaSystem>();
        var wounds = entities.System<WoundSystem>();
        var hands = entities.System<SharedHandsSystem>();
        var map = await pair.CreateTestMap();
        EntityUid patient = default, doctor = default, part = default, transplant = default;
        EntityUid bone = default;
        var chest = scenario is "organ" or "heart" or "lung";
        var organSlot = scenario == "heart" ? "heart" : "lungs";
        var operation = scenario switch
        {
            "bone" => "SurgeryMendBones",
            "organ" => "SurgeryHealOrgans",
            "brute" => "SurgeryTendWoundsBrute",
            "burn" => "SurgeryTendWoundsBurn",
            "bleed" => "SurgeryStopBloodOutput",
            "heart" => "SurgeryRemoveHeart",
            "arm" => "SurgeryRemovePart",
            "stump" => "SurgeryFixDismemberment",
            _ => "SurgeryRemoveLungs"
        };

        await server.WaitAssertion(() =>
        {
            patient = entities.SpawnAttachedTo(species, map.GridCoords);
            doctor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            // Keep the sterile test map from causing atmospheric injuries during long procedures.
            foreach (var actor in new[] { patient, doctor })
            {
                entities.EnsureComponent<BreathingImmunityComponent>(actor);
                entities.EnsureComponent<PressureImmunityComponent>(actor);
            }
            entities.System<StandingStateSystem>().Down(patient);
            entities.EnsureComponent<SurgerySpeedModifierComponent>(doctor).SpeedModifier = 20;
            part = chest
                ? body.GetBodyChildrenOfType(patient, BodyPartType.Chest).Single().Id
                : body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            var woundable = entities.GetComponent<WoundableComponent>(part);
            if (scenario is "bone" or "organ")
            {
                bone = woundable.Bone.ContainedEntities.Single();
                Assert.That(trauma.TryInflictTrauma((part, woundable), scenario == "bone" ? "BoneDamage" : "OrganDamage", 30), Is.True);
            }
            else if (scenario is "brute" or "burn")
            {
                var damage = scenario == "brute" ? "Blunt" : scenario == "burn" ? "Heat" : "Slash";
                Assert.That(wounds.TryInduceWound(part, damage, 4, out var injury), Is.True);
                Assert.That(wounds.CanHealWound(injury!.Value.Owner), Is.True);
            }
            else if (scenario == "arm")
            {
                transplant = part;
            }
            else if (scenario == "stump")
            {
                var hand = body.GetBodyChildrenOfType(patient, BodyPartType.Hand, symmetry: BodyPartSymmetry.Left).Single().Id;
                Assert.That(trauma.TryInflictTrauma((hand, entities.GetComponent<WoundableComponent>(hand)), TraumaSystem.Dismemberment, 15), Is.True);
                Assert.That(trauma.HasWoundableTrauma(part, TraumaSystem.Dismemberment), Is.True);
            }
            else if (scenario is "heart" or "lung")
            {
                transplant = entities.SpawnAttachedTo(scenario == "heart" ? "OrganGoliathHeart" : "OrganHumanLungs", map.GridCoords);
            }
        });

        if (scenario == "bleed")
        {
            await RunOperation("SurgeryOpenIncision", interruptFirst: true);
            await server.WaitAssertion(() =>
            {
                Assert.That(wounds.TryInduceWound(part, "Slash", 10, out var injury), Is.True);
                Assert.That(entities.GetComponent<BleedInflicterComponent>(injury!.Value.Owner).IsBleeding, Is.True);
            });
        }
        if (scenario == "stump")
        {
            await RunOperation("SurgeryOpenIncision", interruptFirst: true);
            var needsClamp = false;
            await server.WaitAssertion(() =>
            {
                var validity = new SurgeryValidEvent(patient, part);
                entities.EventBus.RaiseLocalEvent(surgery.GetSingleton("SurgeryStopBloodOutput")!.Value, ref validity);
                needsClamp = !validity.Cancelled;
            });
            if (needsClamp)
                await RunOperation("SurgeryStopBloodOutput");
        }
        await RunOperation(operation, interruptFirst: scenario is not ("bleed" or "stump"));

        if (scenario == "arm")
        {
            await server.WaitAssertion(() =>
            {
                Assert.That(entities.GetComponent<BodyPartComponent>(transplant).Body, Is.Null);
                part = body.GetBodyChildrenOfType(patient, BodyPartType.Chest).Single().Id;
            });
            await RunOperation("SurgeryAttachLeftArm");
        }

        if (scenario is "heart" or "lung")
        {
            await server.WaitAssertion(() =>
                Assert.That(body.GetPartOrgans(part).Any(o => o.Component.SlotId == organSlot), Is.False));
            await RunOperation(scenario == "heart" ? "SurgeryInsertHeart" : "SurgeryInsertLungs");
        }

        await server.WaitAssertion(() =>
        {
            if (scenario == "bone")
            {
                var comp = entities.GetComponent<BoneComponent>(bone);
                Assert.That(comp.BoneIntegrity, Is.EqualTo(comp.IntegrityCap));
            }
            else if (scenario == "organ")
                Assert.That(body.GetPartOrgans(part).All(o => o.Component.OrganIntegrity == o.Component.IntegrityCap), Is.True);
            else if (scenario is "brute" or "burn")
                Assert.That(wounds.GetWoundableSeverityPoint(part, damageGroup: scenario == "brute" ? "Brute" : "Burn", healable: true), Is.EqualTo(Content.Shared.FixedPoint.FixedPoint2.Zero));
            else if (scenario == "bleed")
                Assert.That(wounds.GetWoundableWoundsWithComp<BleedInflicterComponent>(part).Any(w => w.Comp2.IsBleeding), Is.False);
            else if (scenario == "arm")
            {
                Assert.That(entities.GetComponent<BodyPartComponent>(transplant).Body, Is.EqualTo(patient));
                Assert.That(entities.HasComponent<BodyPartReattachedComponent>(transplant), Is.False);
            }
            else if (scenario == "stump")
            {
                Assert.That(trauma.HasWoundableTrauma(part, TraumaSystem.Dismemberment), Is.False);
                Assert.That(entities.HasComponent<IncisionOpenComponent>(part), Is.False);
                Assert.That(entities.HasComponent<SkinRetractedComponent>(part), Is.False, "Stitching the stump must not preserve the old retraction.");
                Assert.That(entities.HasComponent<BodyPartSawedComponent>(part), Is.False);
                Assert.That(entities.HasComponent<BonesOpenComponent>(part), Is.False);
            }
            else
            {
                Assert.That(entities.GetComponent<OrganComponent>(transplant).Body, Is.EqualTo(patient));
                Assert.That(entities.HasComponent<OrganReattachedComponent>(transplant), Is.False);
            }
        });

        await RunOperation(chest || scenario == "arm" ? "SurgeryCloseIncisionChest" : "SurgeryCloseIncision");
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.HasComponent<IncisionOpenComponent>(part), Is.False);
            Assert.That(entities.HasComponent<SkinRetractedComponent>(part), Is.False);
            Assert.That(entities.HasComponent<BonesSawedComponent>(part), Is.False);
            Assert.That(entities.HasComponent<BonesOpenComponent>(part), Is.False);
            Assert.That(entities.HasComponent<InternalBleedersClampedComponent>(part), Is.False);
        });
        // A new incision on the same part must require all its steps again.
        await server.WaitAssertion(() =>
            Assert.That(surgery.GetNextStep(patient, part, surgery.GetSingleton("SurgeryOpenIncision")!.Value, doctor)?.Step, Is.EqualTo(0)));
        await pair.CleanReturnAsync();

        async Task RunOperation(string operationId, bool interruptFirst = false)
        {
            for (var i = 0; i < 30; i++)
            {
                var finished = false;
                EntityUid tool = default;
                EntProtoId stepId = default;
                string stepOperation = "";
                await server.WaitAssertion(() =>
                {
                    var requested = surgery.GetSingleton(operationId)!.Value;
                    var validity = new SurgeryValidEvent(patient, part);
                    entities.EventBus.RaiseLocalEvent(requested, ref validity);
                    if (validity.Cancelled && i > 0)
                    {
                        finished = true;
                        return;
                    }

                    var next = surgery.GetNextStep(patient, part, requested, doctor);
                    if (next == null)
                    {
                        finished = true;
                        return;
                    }

                    stepId = next.Value.Surgery.Comp.Steps[next.Value.Step];
                    stepOperation = entities.GetComponent<MetaDataComponent>(next.Value.Surgery).EntityPrototype!.ID;
                    foreach (var held in hands.EnumerateHeld(doctor).ToArray())
                        Assert.That(hands.TryDrop(doctor, held), Is.True);
                    tool = stepId.Id switch
                    {
                        "SurgeryStepOpenIncisionScalpel" or "SurgeryStepCarefulIncisionScalpel" or "SurgeryStepRemoveSeveredSkin" => entities.SpawnAttachedTo("Scalpel", map.GridCoords),
                        "SurgeryStepRetractSkin" or "SurgeryStepPriseOpenBones" or "SurgeryStepCloseBones" => entities.SpawnAttachedTo("Retractor", map.GridCoords),
                        "SurgeryStepSawBones" or "SurgeryStepSawFeature" or "SurgeryStepRemoveFeature" or "SurgeryStepRemoveLeftoverBones" => entities.SpawnAttachedTo("Saw", map.GridCoords),
                        "SurgeryStepClampBleeders" or "SurgeryStepClampInternalBleeders" or "SurgeryStepHealOrgans" or
                            "SurgeryStepRepairBruteTissue" or "SurgeryStepRepairBurnTissue" or "SurgeryStepRemoveOrgan" => entities.SpawnAttachedTo("Hemostat", map.GridCoords),
                        "SurgeryStepMendBones" or "SurgeryStepSealBones" or "SurgeryStepSealRibcage" => entities.SpawnAttachedTo("BoneGel", map.GridCoords),
                        "SurgeryStepCloseIncision" or "SurgeryStepSealTendWound" or "SurgeryStepSealOrganWound" or "SurgeryStepSealWounds" => entities.SpawnAttachedTo("Cautery", map.GridCoords),
                        "SurgeryStepCloseBloodOutputs" or "SurgeryStepSealDismembermentWound" => entities.SpawnAttachedTo("MedicalStitches", map.GridCoords),
                        "SurgeryStepInsertHeart" or "SurgeryStepInsertLungs" or "SurgeryStepInsertFeature" => transplant,
                        _ => throw new System.InvalidOperationException($"Unexpected step {stepId}")
                    };
                    Assert.That(hands.TryPickup(doctor, tool), Is.True, stepId.Id);
                    Assert.That(surgery.TryDoSurgeryStep(patient, part, doctor, stepOperation, stepId, out var error), Is.True,
                        $"{operationId}: {stepOperation}/{stepId}: {error}");
                    if (interruptFirst && i == 0)
                        Assert.That(hands.TryDrop(doctor, tool), Is.True);
                });
                if (finished)
                    return;

                await server.WaitRunTicks(45);
                if (interruptFirst && i == 0)
                {
                    await server.WaitAssertion(() =>
                    {
                        var next = surgery.GetNextStep(patient, part, surgery.GetSingleton(operationId)!.Value, doctor);
                        Assert.That(next, Is.Not.Null);
                        Assert.That(next!.Value.Surgery.Comp.Steps[next.Value.Step], Is.EqualTo(stepId),
                            "Dropping the tool must cancel the action without advancing the surgery.");
                    });
                }
            }

            Assert.Fail($"{operationId} did not finish in 30 attempts.");
        }
    }

}
