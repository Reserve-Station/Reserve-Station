using System.Linq;
using Content.Server._Shitmed.Medical.Surgery;
using Content.Server.Body.Systems;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._Shitmed.Medical.Surgery.Conditions;
using Content.Shared._Shitmed.Medical.Surgery.Steps.Parts;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Systems;
using Content.Shared.Body.Part;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgeryTendingAvailabilityTest
{
    [TestCase("MobIPC")]
    [TestCase("MobSynth")]
    [TestCase("MobHuman")]
    public async Task GenericIncisionDoesNotOfferEmptyTissueTreatment(string species)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var patient = entities.SpawnAttachedTo(species, map.GridCoords);
            var doctor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var part = body.GetBodyChildrenOfType(patient, BodyPartType.Chest).Single().Id;
            var open = surgery.GetSingleton("SurgeryOpenIncision")!.Value;
            var blunt = surgery.GetSingleton("SurgeryTendWoundsBrute")!.Value;
            var burn = surgery.GetSingleton("SurgeryTendWoundsBurn")!.Value;
            Assert.That(Valid(blunt), Is.False);
            Assert.That(Valid(burn), Is.False);
            var scalpel = entities.SpawnAttachedTo("Scalpel", map.GridCoords);
            var step = surgery.GetSingleton("SurgeryStepOpenIncisionScalpel")!.Value;
            var ev = new SurgeryStepEvent(doctor, patient, part, scalpel, open, step, false);
            entities.EventBus.RaiseLocalEvent(step, ref ev);
            Assert.That(entities.HasComponent<IncisionOpenComponent>(part), Is.True);
            Assert.That(Valid(blunt), Is.False);
            Assert.That(Valid(burn), Is.False);

            bool Valid(EntityUid operation)
            {
                var check = new SurgeryValidEvent(patient, part);
                entities.EventBus.RaiseLocalEvent(operation, ref check);
                return !check.Cancelled;
            }
        });

        await pair.CleanReturnAsync();
    }

    [TestCase("Blunt", "SurgeryTendWoundsBrute", "SurgeryTendWoundsBurn", "SurgeryStepRepairBruteTissue")]
    [TestCase("Heat", "SurgeryTendWoundsBurn", "SurgeryTendWoundsBrute", "SurgeryStepRepairBurnTissue")]
    public async Task ActualTissueTreatmentRemainsAvailableUntilSeal(string damage, string operationId, string otherId, string repairStep)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var wounds = entities.System<WoundSystem>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var patient = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var doctor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var part = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            Assert.That(wounds.TryInduceWound(part, damage, 4, out var injury), Is.True);
            Assert.That(wounds.CanHealWound(injury!.Value.Owner), Is.True);
            var treatment = surgery.GetSingleton(operationId)!.Value;
            var other = surgery.GetSingleton(otherId)!.Value;
            Assert.That(Valid(treatment), Is.True);
            Assert.That(Valid(other), Is.False);
            // Begin from a generic incision, as often happens during another procedure.
            Step(surgery.GetSingleton("SurgeryOpenIncision")!.Value, "SurgeryStepOpenIncisionScalpel", "Scalpel");
            Assert.That(Valid(other), Is.False);
            Step(treatment, repairStep, "Hemostat");
            // Finish any remaining wound points to isolate the completed-treatment availability check.
            wounds.TryHealWoundsOnWoundable(part, 100, out _, ignoreMultipliers: true, ignoreBlockers: true);
            Assert.That(surgery.GetNextStep(patient, part, treatment, doctor)?.Step, Is.EqualTo(2));
            Assert.That(Valid(treatment), Is.True);
            Assert.That(Valid(other), Is.False);
            Step(treatment, "SurgeryStepSealTendWound", "Cautery");
            Assert.That(entities.HasComponent<IncisionOpenComponent>(part), Is.False);
            Assert.That(Valid(treatment), Is.False);
            Step(surgery.GetSingleton("SurgeryOpenIncision")!.Value, "SurgeryStepOpenIncisionScalpel", "Scalpel");
            Assert.That(Valid(treatment), Is.False);

            void Step(EntityUid operation, EntProtoId stepId, string toolId)
            {
                var step = surgery.GetSingleton(stepId)!.Value;
                var tool = entities.SpawnAttachedTo(toolId, map.GridCoords);
                var ev = new SurgeryStepEvent(doctor, patient, part, tool, operation, step, false);
                entities.EventBus.RaiseLocalEvent(step, ref ev);
            }

            bool Valid(EntityUid operation)
            {
                var check = new SurgeryValidEvent(patient, part);
                entities.EventBus.RaiseLocalEvent(operation, ref check);
                return !check.Cancelled;
            }
        });

        await pair.CleanReturnAsync();
    }
    [TestCase("MobHuman", BodyPartType.Head, "SurgeryCloseIncisionHead")]
    [TestCase("MobSynth", BodyPartType.Chest, "SurgeryCloseIncisionChest")]
    [TestCase("MobIPC", BodyPartType.Arm, "SurgeryCloseIncision")]
    public async Task CloseIncisionIsOnlyOfferedWhenThereIsSomethingToClose(string species, BodyPartType partType, string operationId)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var map = await pair.CreateTestMap();
        await server.WaitAssertion(() =>
        {
            var patient = entities.SpawnAttachedTo(species, map.GridCoords);
            var doctor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var part = body.GetBodyChildrenOfType(patient, partType).First().Id;
            var open = surgery.GetSingleton("SurgeryOpenIncision")!.Value;
            var close = surgery.GetSingleton(operationId)!.Value;
            Assert.That(surgery.GetNextStep(patient, part, close, doctor), Is.Null);
            Assert.That(Valid(close), Is.False, "A clean body part has no incision to close.");
            Step(open, "SurgeryStepOpenIncisionScalpel", "Scalpel");
            Assert.That(Valid(close), Is.True);
            Assert.That(entities.HasComponent<IncisionOpenComponent>(part), Is.True);
            Step(close, "SurgeryStepCloseIncision", "Cautery");
            Assert.That(entities.HasComponent<IncisionOpenComponent>(part), Is.False);
            Assert.That(Valid(close), Is.False);
            // A leftover retraction marker still needs the cleanup operation.
            entities.EnsureComponent<SkinRetractedComponent>(part);
            Assert.That(Valid(close), Is.True);
            Step(close, "SurgeryStepCloseIncision", "Cautery");
            Assert.That(Valid(close), Is.False);

            bool Valid(EntityUid operation)
            {
                var check = new SurgeryValidEvent(patient, part);
                entities.EventBus.RaiseLocalEvent(operation, ref check);
                return !check.Cancelled;
            }

            void Step(EntityUid operation, EntProtoId stepId, string toolId)
            {
                var step = surgery.GetSingleton(stepId)!.Value;
                var tool = entities.SpawnAttachedTo(toolId, map.GridCoords);
                var ev = new SurgeryStepEvent(doctor, patient, part, tool, operation, step, false);
                entities.EventBus.RaiseLocalEvent(step, ref ev);
            }
        });
        await pair.CleanReturnAsync();
    }

}