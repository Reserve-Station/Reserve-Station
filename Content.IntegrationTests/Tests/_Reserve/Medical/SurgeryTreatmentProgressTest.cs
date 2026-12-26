using System.Collections.Generic;
using System.Linq;
using Content.Server._Shitmed.Medical.Surgery;
using Content.Server.Body.Systems;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._Shitmed.Medical.Surgery.Consciousness.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Conditions;
using Content.Shared._Shitmed.Medical.Surgery.Pain.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Steps;
using Content.Shared._Shitmed.Medical.Surgery.Steps.Parts;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Components;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Components;
using Content.Shared.Body.Part;
using Content.Shared.FixedPoint;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Standing;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgeryTreatmentProgressTest
{
    [TestCase(false)]
    [TestCase(true)]
    public async Task TreatmentCompletesWhenSurgicalPainExpiresDuringAction(bool organTreatment)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var trauma = entities.System<TraumaSystem>();
        var consciousness = entities.System<ConsciousnessSystem>();
        var pain = entities.System<PainSystem>();
        var hands = entities.System<SharedHandsSystem>();
        var map = await pair.CreateTestMap();
        EntityUid patient = default, doctor = default, part = default, bone = default, gel = default;
        FixedPoint2 before = default;
        var operation = organTreatment ? "SurgeryHealOrgans" : "SurgeryMendBones";
        var treatment = organTreatment ? "SurgeryStepHealOrgans" : "SurgeryStepMendBones";

        await server.WaitAssertion(() =>
        {
            patient = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            doctor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            entities.System<StandingStateSystem>().Down(patient);
            entities.EnsureComponent<SurgerySpeedModifierComponent>(doctor).SpeedModifier = 2f;
            part = organTreatment
                ? body.GetBodyChildrenOfType(patient, BodyPartType.Chest).Single().Id
                : body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            var woundable = entities.GetComponent<WoundableComponent>(part);
            bone = woundable.Bone.ContainedEntities.Single();
            var boneComp = entities.GetComponent<BoneComponent>(bone);
            Assert.That(trauma.TryInflictTrauma((part, woundable), organTreatment ? "OrganDamage" : "BoneDamage", 40), Is.True);
            Assert.That(Integrity(), Is.LessThan(organTreatment
                ? body.GetPartOrgans(part).Aggregate(FixedPoint2.Zero, (sum, o) => sum + o.Component.IntegrityCap)
                : boneComp.IntegrityCap));
            var open = surgery.GetSingleton("SurgeryOpenIncision")!.Value;
            var mend = surgery.GetSingleton(operation)!.Value;
            RunStep(open, "SurgeryStepOpenIncisionScalpel", "Scalpel");
            RunStep(open, "SurgeryStepRetractSkin", "Retractor");
            if (!organTreatment)
                RunStep(mend, "SurgeryStepSawBones", "Saw");
            RunStep(mend, "SurgeryStepClampInternalBleeders", "Hemostat");
            Assert.That(surgery.GetNextStep(patient, part, mend, doctor)?.Step, Is.EqualTo(organTreatment ? 1 : 2));
            gel = entities.SpawnAttachedTo(organTreatment ? "Hemostat" : "BoneGel", map.GridCoords);
            Assert.That(hands.TryPickup(doctor, gel), Is.True);
            before = Integrity();
            Assert.That(surgery.TryDoSurgeryStep(patient, part, doctor, operation, treatment, out var error), Is.True, error.ToString());

            // The temporary pain marker may expire while the surgeon is treating the patient.
            Assert.That(consciousness.TryGetNerveSystem(patient, out var nerve), Is.True);
            Assert.That(pain.TryRemovePainModifier(nerve!.Value.Owner, part, "SurgeryPain", nerve.Value.Comp), Is.True);
            Assert.That(entities.HasComponent<IncisionOpenComponent>(part), Is.True);
            Assert.That(entities.HasComponent<SkinRetractedComponent>(part), Is.True);

            void RunStep(EntityUid operation, EntProtoId stepId, string toolId)
            {
                var step = surgery.GetSingleton(stepId)!.Value;
                var tool = entities.SpawnAttachedTo(toolId, map.GridCoords);
                var ev = new SurgeryStepEvent(doctor, patient, part, tool, operation, step, false);
                entities.EventBus.RaiseLocalEvent(step, ref ev);
            }
        });

        await server.WaitRunTicks(360);
        await server.WaitAssertion(() =>
        {
            Assert.That(Integrity(), Is.GreaterThan(before),
                "A completed treatment must heal the affected tissue even if surgical pain has expired.");
            Assert.That(entities.HasComponent<IncisionOpenComponent>(part), Is.True);
            Assert.That(entities.HasComponent<SkinRetractedComponent>(part), Is.True);
        });

        await pair.CleanReturnAsync();

        FixedPoint2 Integrity() => organTreatment
            ? body.GetPartOrgans(part).Aggregate(FixedPoint2.Zero, (sum, o) => sum + o.Component.OrganIntegrity)
            : entities.GetComponent<BoneComponent>(bone).BoneIntegrity;
    }
    [Test]
    public async Task PainCannotChangeCompletionOfAnySurgicalStep()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var consciousness = entities.System<ConsciousnessSystem>();
        var pain = entities.System<PainSystem>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var patient = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var part = body.GetBodyChildrenOfType(patient, BodyPartType.Chest).Single().Id;
            Assert.That(consciousness.TryGetNerveSystem(patient, out var nerve), Is.True);
            var checks = new List<(EntityUid Operation, EntityUid Step, EntProtoId Label, bool Complete)>();
            foreach (var operationId in surgery.AllSurgeries)
            {
                if (surgery.GetSingleton(operationId) is not { } operation)
                    continue;

                foreach (var stepId in entities.GetComponent<SurgeryComponent>(operation).Steps)
                {
                    if (surgery.GetSingleton(stepId) is not { } step || !entities.HasComponent<SurgeryStepPainInflicterComponent>(step))
                        continue;

                    checks.Add((operation, step, stepId, IsComplete(operation, step)));
                }
            }

            Assert.That(checks.Select(c => c.Label).Distinct().Count(), Is.GreaterThanOrEqualTo(20));
            Assert.That(pain.TryAddPainModifier(nerve!.Value.Owner, part, "SurgeryPain", 1, nerveSys: nerve.Value.Comp), Is.True);

            foreach (var check in checks)
                Assert.That(IsComplete(check.Operation, check.Step), Is.EqualTo(check.Complete), check.Label.ToString());

            bool IsComplete(EntityUid operation, EntityUid step)
            {
                var ev = new SurgeryStepCompleteCheckEvent(patient, part, operation);
                entities.EventBus.RaiseLocalEvent(step, ref ev);
                return !ev.Cancelled;
            }
        });

        await pair.CleanReturnAsync();
    }
    [TestCase("Slash", "Brute", "SurgeryTendWoundsBrute")]
    [TestCase("Heat", "Burn", "SurgeryTendWoundsBurn")]
    public async Task TendingDoesNotGetStuckOnUntreatableWound(string damageType, string group, string operation)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var wounds = entities.System<Content.Shared._Shitmed.Medical.Surgery.Wounds.Systems.WoundSystem>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var patient = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var doctor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var part = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            Assert.That(wounds.TryCreateWound(part, damageType == "Slash" ? "SlashScar" : "BurnScar", 5f, out var scar, group), Is.True);
            Assert.That(wounds.CanHealWound(scar!.Value.Owner), Is.False);
            entities.EnsureComponent<IncisionOpenComponent>(part);
            var operationEnt = surgery.GetSingleton(operation)!.Value;
            Assert.That(surgery.GetNextStep(patient, part, operationEnt, doctor)?.Step, Is.EqualTo(2),
                "An untreatable scar must not keep the tissue repair step active and prevent closing the incision.");

            Assert.That(wounds.TryInduceWound(part, group == "Brute" ? "Blunt" : "Heat", 4f, out var fresh), Is.True);
            Assert.That(wounds.CanHealWound(fresh!.Value.Owner), Is.True);
            Assert.That(surgery.GetNextStep(patient, part, operationEnt, doctor)?.Step, Is.EqualTo(1),
                "A fresh treatable wound must still require tissue repair.");
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task BleedingOperationRemainsAvailableUntilClampedTissueIsStitched()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var wounds = entities.System<Content.Shared._Shitmed.Medical.Surgery.Wounds.Systems.WoundSystem>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var patient = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var doctor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var part = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            Assert.That(wounds.TryInduceWound(part, "Slash", 5f, out var cut), Is.True);
            var bleeding = entities.GetComponent<Content.Shared._Shitmed.Medical.Surgery.Traumas.Components.BleedInflicterComponent>(cut!.Value.Owner);
            Assert.That(bleeding.IsBleeding, Is.True);
            entities.EnsureComponent<IncisionOpenComponent>(part);
            entities.EnsureComponent<SkinRetractedComponent>(part);
            var operation = surgery.GetSingleton("SurgeryStopBloodOutput")!.Value;
            var clamp = surgery.GetSingleton("SurgeryStepClampBleeders")!.Value;
            var hemostat = entities.SpawnAttachedTo("Hemostat", map.GridCoords);

            for (var i = 0; i < 50 && bleeding.IsBleeding; i++)
            {
                var ev = new SurgeryStepEvent(doctor, patient, part, hemostat, operation, clamp, false);
                entities.EventBus.RaiseLocalEvent(clamp, ref ev);
            }

            Assert.That(bleeding.IsBleeding, Is.False);
            Assert.That(entities.HasComponent<BleedersClampedComponent>(part), Is.True);
            var valid = new SurgeryValidEvent(patient, part);
            entities.EventBus.RaiseLocalEvent(operation, ref valid);
            Assert.That(valid.Cancelled, Is.False,
                "The operation must remain available until the clamped tissue is stitched.");
            Assert.That(surgery.GetNextStep(patient, part, operation, doctor)?.Step, Is.EqualTo(1));

            var stitches = entities.SpawnAttachedTo("MedicalStitches", map.GridCoords);
            var stitchStep = surgery.GetSingleton("SurgeryStepCloseBloodOutputs")!.Value;
            var stitch = new SurgeryStepEvent(doctor, patient, part, stitches, operation, stitchStep, false);
            entities.EventBus.RaiseLocalEvent(stitchStep, ref stitch);
            Assert.That(entities.HasComponent<BleedersClampedComponent>(part), Is.False);
            valid = new SurgeryValidEvent(patient, part);
            entities.EventBus.RaiseLocalEvent(operation, ref valid);
            Assert.That(valid.Cancelled, Is.True, "The completed bleeding procedure must disappear.");
        });

        await pair.CleanReturnAsync();
    }
}
