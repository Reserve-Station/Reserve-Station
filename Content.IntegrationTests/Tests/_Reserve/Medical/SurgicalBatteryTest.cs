using System.Linq;
using Content.Server._EinsteinEngines.Power;
using Content.Server._EinsteinEngines.Silicon.Charge;
using Content.Server._Shitmed.Medical.Surgery;
using Content.Server.Atmos.Components;
using Content.Server.Body.Systems;
using Content.Server.Power.EntitySystems;
using Content.Server.Medical;
using Content.Shared._Afterlight.Silicons.Synths.Battery;
using Content.Shared._Reserve.Medical;
using Content.Shared._Shitmed.Body.Components;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._Shitmed.Medical.Surgery.Conditions;
using Content.Shared._Shitmed.Medical.Surgery.Steps.Parts;
using Content.Shared.Body.Part;
using Content.Shared.Buckle;
using Content.Shared.Containers.ItemSlots;
using Content.Shared._EinsteinEngines.Silicon.Death;
using Content.Shared.Electrocution;
using Content.Shared.Emp;
using Content.Shared.FixedPoint;
using Content.Shared.Mind;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Power.Components;
using Content.Shared.PowerCell;
using Content.Shared.PowerCell.Components;
using Content.Shared.Standing;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgicalBatteryTest
{
    [TestCase("MobSynth", "PowerCellHyper")]
    [TestCase("MobSynth", "PowerCellAntiqueProto")]
    [TestCase("MobSynth", "PowerCellBluespaceSMG")]
    [TestCase("MobIPC", "PowerCellHyper")]
    [TestCase("MobIPC", "PowerCellAntiqueProto")]
    [TestCase("MobIPC", "PowerCellBluespaceSMG")]
    [TestCase("MobSynth", "PowerCellMicroreactor")]
    [TestCase("MobIPC", "PowerCellMicroreactor")]
    public async Task TimedBatteryReplacementPreservesTheActualCell(string species, string cellPrototype)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var slots = entities.System<ItemSlotsSystem>();
        var power = entities.System<PowerCellSystem>();
        var battery = entities.System<BatterySystem>();
        var hands = entities.System<SharedHandsSystem>();
        var map = await pair.CreateTestMap();
        EntityUid patient = default, doctor = default, chest = default, original = default, replacement = default;
        var cellSlot = "surgical_battery";
        float expectedCapacity = 0;
        float chargeBeforeTick = 0;
        var synth = species == "MobSynth";

        await server.WaitAssertion(() =>
        {
            patient = entities.SpawnAttachedTo(species, map.GridCoords);
            doctor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            foreach (var actor in new[] { patient, doctor })
            {
                entities.EnsureComponent<BreathingImmunityComponent>(actor);
                entities.EnsureComponent<PressureImmunityComponent>(actor);
            }
            var minds = entities.System<SharedMindSystem>();
            minds.TransferTo(minds.CreateMind(null, "Battery surgery test"), patient);
            var table = entities.SpawnAttachedTo("OperatingTable", map.GridCoords);
            Assert.That(entities.System<SharedBuckleSystem>().TryBuckle(patient, doctor, table), Is.True);
            entities.EnsureComponent<SurgerySpeedModifierComponent>(doctor).SpeedModifier = 20;
            chest = body.GetBodyChildrenOfType(patient, BodyPartType.Chest).Single().Id;
            Assert.That(entities.HasComponent<SurgicalBatterySlotComponent>(patient), Is.True);
            Assert.That(power.TryGetBatteryFromSlot(patient, out var initial), Is.True);
            original = initial!.Value.Owner;
            Assert.That(initial.Value.Comp.MaxCharge, Is.EqualTo(synth ? 720f : 1080f));
            Assert.That(battery.GetCharge(original), Is.EqualTo(initial.Value.Comp.MaxCharge));
            Assert.That(slots.TryGetSlot(patient, cellSlot, out var slot), Is.True);
            Assert.That(slot!.Locked, Is.True);
            Assert.That(slots.TryEject(patient, cellSlot, doctor, out _), Is.False);
            Assert.That(Valid("SurgeryRemoveSynthPowerCell", chest), Is.True);
            Assert.That(Valid("SurgeryInsertSynthPowerCell", chest), Is.False);
            var head = body.GetBodyChildrenOfType(patient, BodyPartType.Head).Single().Id;
            Assert.That(Valid("SurgeryRemoveSynthPowerCell", head), Is.False);
            replacement = entities.SpawnAttachedTo(cellPrototype, map.GridCoords);
            expectedCapacity = entities.GetComponent<BatteryComponent>(replacement).MaxCharge;
            battery.SetCharge(replacement, expectedCapacity / 2f);
        });

        await RunOperation("SurgeryRemoveSynthPowerCell");
        await server.WaitAssertion(() =>
        {
            Assert.That(power.TryGetBatteryFromSlot(patient, out _), Is.False);
            var emptyScan = entities.System<HealthAnalyzerSystem>().FetchSurgicalBatteryData(patient);
            Assert.That(emptyScan, Is.Not.Null);
            Assert.That(emptyScan!.Value.Cell, Is.Null);
            Assert.That(entities.EntityExists(original), Is.True);
            Assert.That(slots.TryGetSlot(patient, cellSlot, out var slot), Is.True);
            Assert.That(slot!.Locked, Is.True);
            Assert.That(Valid("SurgeryInsertSynthPowerCell", chest), Is.True);
            Assert.That(Valid("SurgeryRemoveSynthPowerCell", chest), Is.False);
            Assert.That(slots.TryInsert(patient, cellSlot, replacement, doctor), Is.False);
            if (synth)
                Assert.That(entities.GetComponent<SynthBatteryComponent>(patient).Unpowered, Is.True);
            else
                Assert.That(entities.GetComponent<SiliconDownOnDeadComponent>(patient).Dead, Is.True);
        });

        await RunOperation("SurgeryInsertSynthPowerCell");
        await server.WaitRunTicks(75);
        await server.WaitAssertion(() =>
        {
            Assert.That(power.TryGetBatteryFromSlot(patient, out var installed), Is.True);
            Assert.That(installed!.Value.Owner, Is.EqualTo(replacement));
            Assert.That(installed.Value.Comp.MaxCharge, Is.EqualTo(expectedCapacity));
            var scan = entities.System<HealthAnalyzerSystem>().FetchSurgicalBatteryData(patient);
            Assert.That(scan, Is.Not.Null);
            Assert.That(scan!.Value.Cell, Is.EqualTo(entities.GetNetEntity(replacement)));
            Assert.That(scan.Value.ConditionPercent, Is.EqualTo(FixedPoint2.New(100)));
            Assert.That(battery.GetCharge(replacement), Is.LessThan(expectedCapacity), "Charge must not be used as battery condition.");
            Assert.That(battery.GetCharge(replacement), Is.InRange(expectedCapacity / 2 - 20, expectedCapacity));
            Assert.That(slots.TryGetSlot(patient, cellSlot, out var slot), Is.True);
            Assert.That(slot!.Locked, Is.True);
            Assert.That(slots.TryEject(patient, cellSlot, doctor, out _), Is.False);
            Assert.That(Valid("SurgeryInsertSynthPowerCell", chest), Is.False);
            Assert.That(Valid("SurgeryRemoveSynthPowerCell", chest), Is.True);
            if (synth)
            {
                Assert.That(entities.System<SynthBatterySystem>().TryGetBattery(patient, out var actual), Is.True);
                Assert.That(actual!.Value.Owner, Is.EqualTo(replacement));
                Assert.That(entities.GetComponent<SynthBatteryComponent>(patient).Unpowered, Is.False);
                var carried = entities.SpawnAttachedTo("PowerCellMedium", map.GridCoords);
                Assert.That(hands.TryPickup(patient, carried), Is.True);
                battery.SetCharge(carried, 0);
                Assert.That(entities.GetComponent<SynthBatteryComponent>(patient).Unpowered, Is.False,
                    "A depleted cell carried in the hand must not power down a synth.");
            }
            else
            {
                Assert.That(entities.System<SynthBatterySystem>().TryGetBattery(patient, out _), Is.False,
                    "An IPC power slot must not be treated as a synth organ.");
                Assert.That(entities.System<SiliconChargeSystem>().TryGetSiliconBattery(patient, out _, out var actual), Is.True);
                Assert.That(actual, Is.EqualTo(replacement));
                Assert.That(entities.System<BatteryDrinkerSystem>().SearchForDrinker(patient, out var chargeTarget), Is.True);
                Assert.That(chargeTarget, Is.EqualTo(replacement));
                Assert.That(entities.GetComponent<SiliconDownOnDeadComponent>(patient).Dead, Is.False);
            }
        });

        await server.WaitAssertion(() =>
        {
            // Exercise the real cell's recharge or drain, not a copied battery value on the body.
            battery.SetCharge(replacement, expectedCapacity / 2f);
            chargeBeforeTick = battery.GetCharge(replacement);
        });
        await server.WaitRunTicks(120);
        await server.WaitAssertion(() =>
        {
            var current = battery.GetCharge(replacement);
            if (entities.HasComponent<BatterySelfRechargerComponent>(replacement))
                Assert.That(current, Is.GreaterThan(chargeBeforeTick));
            else
                Assert.That(current, Is.LessThan(chargeBeforeTick));

            // Synth EMP also deals shock damage which the existing synth shock system converts to charge.
            var emp = new EmpPulseEvent(250, false, false, TimeSpan.FromSeconds(1), null);
            entities.EventBus.RaiseLocalEvent(patient, ref emp);
            Assert.That(emp.Affected, Is.True);
            Assert.That(battery.GetCharge(replacement), Is.LessThan(current));

            if (!synth)
            {
                var beforeShock = battery.GetCharge(replacement);
                entities.EventBus.RaiseLocalEvent(patient, new ElectrocutedEvent(patient, null, 1, 10));
                Assert.That(battery.GetCharge(replacement), Is.GreaterThan(beforeShock));
            }
        });

        await RunOperation("SurgeryCloseIncisionChest");
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.HasComponent<IncisionOpenComponent>(chest), Is.False);
            Assert.That(power.TryGetBatteryFromSlot(patient, out var stillInstalled), Is.True);
            Assert.That(stillInstalled!.Value.Owner, Is.EqualTo(replacement));
        });
        if (cellPrototype == "PowerCellHyper")
        {
            await server.WaitAssertion(() => battery.SetCharge(replacement, 0));
            await server.WaitRunTicks(75);
            await server.WaitAssertion(() =>
            {
                Assert.That(battery.GetCharge(replacement), Is.EqualTo(0f));
                Assert.That(entities.System<HealthAnalyzerSystem>().FetchSurgicalBatteryData(patient)!.Value.ConditionPercent,
                    Is.EqualTo(FixedPoint2.New(100)));
                if (synth)
                    Assert.That(entities.GetComponent<SynthBatteryComponent>(patient).Unpowered, Is.True);
                else
                    Assert.That(entities.GetComponent<SiliconDownOnDeadComponent>(patient).Dead, Is.True);
                battery.SetCharge(replacement, expectedCapacity / 2f);
            });
            await server.WaitRunTicks(75);
            await server.WaitAssertion(() =>
            {
                if (synth)
                    Assert.That(entities.GetComponent<SynthBatteryComponent>(patient).Unpowered, Is.False);
                else
                    Assert.That(entities.GetComponent<SiliconDownOnDeadComponent>(patient).Dead, Is.False);
            });

            // Reopen the incision, remove the replacement, reinstall the original and close again.
            var removedReplacement = replacement;
            await RunOperation("SurgeryRemoveSynthPowerCell");
            await server.WaitAssertion(() =>
            {
                Assert.That(power.TryGetBatteryFromSlot(patient, out _), Is.False);
                Assert.That(entities.EntityExists(removedReplacement), Is.True);
                replacement = original;
                battery.SetCharge(replacement, entities.GetComponent<BatteryComponent>(replacement).MaxCharge * 0.8f);
            });
            await RunOperation("SurgeryInsertSynthPowerCell");
            await RunOperation("SurgeryCloseIncisionChest");
            await server.WaitRunTicks(75);
            await server.WaitAssertion(() =>
            {
                Assert.That(power.TryGetBatteryFromSlot(patient, out var reinstalled), Is.True);
                Assert.That(reinstalled!.Value.Owner, Is.EqualTo(original));
                Assert.That(entities.HasComponent<IncisionOpenComponent>(chest), Is.False);
                Assert.That(slots.TryEject(patient, cellSlot, doctor, out _), Is.False);
                Assert.That(entities.EntityExists(removedReplacement), Is.True);
            });
        }
        await pair.CleanReturnAsync();

        bool Valid(string operation, EntityUid part)
        {
            var ev = new SurgeryValidEvent(patient, part);
            entities.EventBus.RaiseLocalEvent(surgery.GetSingleton(operation)!.Value, ref ev);
            return !ev.Cancelled;
        }

        async Task RunOperation(string operation)
        {
            for (var i = 0; i < 20; i++)
            {
                var done = false;
                await server.WaitAssertion(() =>
                {
                    if (i > 0 && !Valid(operation, chest))
                    {
                        done = true;
                        return;
                    }

                    var next = surgery.GetNextStep(patient, chest, surgery.GetSingleton(operation)!.Value, doctor);
                    if (next == null)
                    {
                        done = true;
                        return;
                    }

                    var step = next.Value.Surgery.Comp.Steps[next.Value.Step];
                    var operationId = entities.GetComponent<MetaDataComponent>(next.Value.Surgery).EntityPrototype!.ID;
                    if (operationId == "SurgeryRemoveSynthPowerCell")
                        Assert.That(step.Id, Is.EqualTo("SurgeryStepRemoveSurgicalPowerCell"));
                    foreach (var held in hands.EnumerateHeld(doctor).ToArray())
                        Assert.That(hands.TryDrop(doctor, held), Is.True);
                    if (step.Id == "SurgeryStepInsertSurgicalPowerCell")
                    {
                        var wrong = entities.SpawnAttachedTo("Scalpel", map.GridCoords);
                        Assert.That(hands.TryPickup(doctor, wrong), Is.True);
                        Assert.That(surgery.TryDoSurgeryStep(patient, chest, doctor, operationId, step, out var wrongError), Is.False);
                        Assert.That(wrongError, Is.EqualTo(StepInvalidReason.ToolInvalid));
                        Assert.That(hands.TryDrop(doctor, wrong), Is.True);
                    }

                    var tool = step.Id switch
                    {
                        "SurgeryStepOpenIncisionScalpel" => entities.SpawnAttachedTo("Scalpel", map.GridCoords),
                        "SurgeryStepRetractSkin" or "SurgeryStepPriseOpenBones" or "SurgeryStepCloseBones" => entities.SpawnAttachedTo("Retractor", map.GridCoords),
                        "SurgeryStepSawBones" => entities.SpawnAttachedTo("Saw", map.GridCoords),
                        "SurgeryStepClampBleeders" or "SurgeryStepRemoveSurgicalPowerCell" => entities.SpawnAttachedTo("Hemostat", map.GridCoords),
                        "SurgeryStepSealRibcage" => entities.SpawnAttachedTo("BoneGel", map.GridCoords),
                        "SurgeryStepCloseIncision" => entities.SpawnAttachedTo("Cautery", map.GridCoords),
                        "SurgeryStepInsertSurgicalPowerCell" => replacement,
                        _ => throw new System.InvalidOperationException($"Unexpected surgery step {step}")
                    };
                    Assert.That(hands.TryPickup(doctor, tool), Is.True, step.Id);
                    Assert.That(surgery.TryDoSurgeryStep(patient, chest, doctor, operationId, step, out var error), Is.True,
                        $"{operationId}/{step}: {error}");
                });
                if (done)
                    return;
                await server.WaitRunTicks(45);
            }
            Assert.Fail($"{operation} did not finish in 20 steps.");
        }
    }
}