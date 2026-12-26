using System.Linq;
using System.Numerics;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Content.Server._Shitmed.Autodoc.Systems;
using Content.Server._Shitmed.Medical.Surgery;
using Content.Server.Atmos.Components;
using Content.Server.Body.Systems;
using Content.Server.Power.Components;
using Content.Shared._Shitmed.Autodoc;
using Content.Shared._Shitmed.Autodoc.Components;
using Content.Shared._Shitmed.Body.Components;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._Shitmed.Medical.Surgery.Steps.Parts;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Components;
using Content.Shared.Body.Part;
using Content.Shared.Buckle;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Components;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.PowerCell;
using Content.Shared.Storage;
using Content.Shared.Storage.EntitySystems;
using Content.Shared.DeviceLinking.Events;
using Robust.Shared.GameObjects;
using Robust.Shared.Containers;
using Robust.UnitTesting.Pool;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgeryAutodocTest
{
    [TestCase("MobHuman", false, false)]
    [TestCase("MobSynth", false, false)]
    [TestCase("MobHuman", true, false)]
    [TestCase("MobSynth", true, false)]
    [TestCase("MobHuman", false, true)]
    public async Task AutomatedSurgeonFinishesRepeatableTreatmentAndContinuesProgram(string prototype, bool concurrentTreatment, bool boneRepair)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var autodoc = entities.System<AutodocSystem>();
        var wounds = entities.System<WoundSystem>();
        var trauma = entities.System<TraumaSystem>();
        var map = await pair.CreateTestMap();
        EntityUid patient = default, machine = default, left = default, right = default, operatorEntity = default, bone = default;
        int programIndex = default;
        await server.WaitAssertion(() =>
        {
            (patient, machine, operatorEntity) = CreateOperatingRoom(entities, map, prototype);
            var machineComp = entities.GetComponent<AutodocComponent>(machine);
            left = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            right = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Right).Single().Id;
            if (boneRepair)
            {
                var woundable = entities.GetComponent<WoundableComponent>(left);
                bone = woundable.Bone.ContainedEntities.Single();
                Assert.That(trauma.TryInflictTrauma((left, woundable), TraumaSystem.BoneDamage, 50), Is.True);
                Assert.That(entities.GetComponent<BoneComponent>(bone).BoneIntegrity, Is.LessThan(entities.GetComponent<BoneComponent>(bone).IntegrityCap - 17));
            }
            else
            {
                Assert.That(wounds.TryInduceWound(left, "Blunt", 4, out var bruise), Is.True);
                Assert.That(wounds.CanHealWound(bruise!.Value.Owner), Is.True);
            }
            Assert.That(wounds.TryInduceWound(right, "Heat", 4, out var burn), Is.True);
            Assert.That(wounds.CanHealWound(burn!.Value.Owner), Is.True);
            var program = autodoc.CreateProgram((machine, machineComp), "Surgery regression");
            Assert.That(program, Is.Not.Null);
            Assert.That(autodoc.AddStep((machine, machineComp), program!.Value, new SurgeryAutodocStep
            {
                Part = BodyPartType.Arm,
                Symmetry = BodyPartSymmetry.Left,
                Surgery = boneRepair ? "SurgeryMendBones" : "SurgeryTendWoundsBrute",
            }, 0, operatorEntity), Is.True);
            if (boneRepair)
                Assert.That(autodoc.AddStep((machine, machineComp), program.Value, new SurgeryAutodocStep
                {
                    Part = BodyPartType.Arm,
                    Symmetry = BodyPartSymmetry.Left,
                    Surgery = "SurgeryCloseIncision",
                }, 1, operatorEntity), Is.True);
            Assert.That(autodoc.AddStep((machine, machineComp), program.Value, new SurgeryAutodocStep
            {
                Part = BodyPartType.Arm,
                Symmetry = BodyPartSymmetry.Right,
                Surgery = "SurgeryTendWoundsBurn",
            }, boneRepair ? 2 : 1, operatorEntity), Is.True);
            programIndex = program.Value;
        });
        await server.WaitRunTicks(15);
        await server.WaitAssertion(() =>
        {
            var machineComp = entities.GetComponent<AutodocComponent>(machine);
            Assert.That(autodoc.StartProgram((machine, machineComp), programIndex, operatorEntity), Is.True);
        });

        if (concurrentTreatment)
        {
            var treated = false;
            for (var tick = 0; tick < 200 && !treated; tick++)
            {
                await server.WaitRunTicks(1);
                await server.WaitAssertion(() =>
                {
                    var actions = entities.GetComponent<Content.Shared.DoAfter.DoAfterComponent>(machine).DoAfters.Values;
                    if (!actions.Any(action => !action.Cancelled && !action.Completed
                        && action.Args.Event is SurgeryDoAfterEvent { Step.Id: "SurgeryStepRepairBruteTissue" }))
                        return;

                    // Another medic finishes the injury while the machine's action is still pending.
                    wounds.TryHealWoundsOnWoundable(left, 100, out _, ignoreMultipliers: true, ignoreBlockers: true);
                    treated = true;
                });
            }
            Assert.That(treated, Is.True, "The concurrent treatment must occur during the real automated surgery.");
        }
        await server.WaitRunTicks(900);
        await server.WaitAssertion(() =>
        {
            Assert.That(autodoc.IsActive(machine), Is.False, "The complete two-operation program must terminate.");
            var leftComp = entities.GetComponent<WoundableComponent>(left);
            if (boneRepair)
            {
                var repairedBone = entities.GetComponent<BoneComponent>(bone);
                Assert.That(repairedBone.BoneIntegrity, Is.EqualTo(repairedBone.IntegrityCap));
                Assert.That(trauma.HasWoundableTrauma(left, TraumaSystem.BoneDamage), Is.False);
            }
            else
                Assert.That(leftComp.WoundableIntegrity, Is.EqualTo(leftComp.IntegrityCap));
            Assert.That(wounds.GetWoundableSeverityPoint(right, damageGroup: "Burn", healable: true), Is.EqualTo(FixedPoint2.Zero),
                "The repeatable first surgery must not abort the second.");
            Assert.That(entities.HasComponent<IncisionOpenComponent>(left), Is.False);
            Assert.That(entities.HasComponent<IncisionOpenComponent>(right), Is.False);
        });
        await pair.CleanReturnAsync();
    }
    [TestCase("MobSynth")]
    [TestCase("MobIPC")]
    public async Task AutomatedSurgeonCanStoreOldBatteryInstallNewBatteryAndCloseIncision(string prototype)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var autodoc = entities.System<AutodocSystem>();
        var power = entities.System<PowerCellSystem>();
        var slots = entities.System<ItemSlotsSystem>();
        var map = await pair.CreateTestMap();
        EntityUid patient = default, machine = default, operatorEntity = default;
        EntityUid original = default, replacement = default, chest = default;
        var programIndex = 0;

        await server.WaitAssertion(() =>
        {
            (patient, machine, operatorEntity) = CreateOperatingRoom(entities, map, prototype);
            var machineComp = entities.GetComponent<AutodocComponent>(machine);
            chest = body.GetBodyChildrenOfType(patient, BodyPartType.Chest).Single().Id;
            Assert.That(power.TryGetBatteryFromSlot(patient, out var initial), Is.True);
            original = initial!.Value.Owner;
            replacement = entities.SpawnAttachedTo("PowerCellHyper", map.GridCoords);
            Assert.That(entities.System<SharedStorageSystem>().Insert(machine, replacement, out _), Is.True);

            var program = autodoc.CreateProgram((machine, machineComp), "Battery replacement");
            Assert.That(program, Is.Not.Null);
            programIndex = program!.Value;
            IAutodocStep[] steps =
            [
                new SurgeryAutodocStep {Part = BodyPartType.Chest, Surgery = "SurgeryRemoveSynthPowerCell"},
                new StoreItemAutodocStep(),
                new GrabItemAutodocStep {Name = entities.GetComponent<MetaDataComponent>(replacement).EntityName},
                new SurgeryAutodocStep {Part = BodyPartType.Chest, Surgery = "SurgeryInsertSynthPowerCell"},
                new SurgeryAutodocStep {Part = BodyPartType.Chest, Surgery = "SurgeryCloseIncisionChest"},
            ];
            for (var index = 0; index < steps.Length; index++)
                Assert.That(autodoc.AddStep((machine, machineComp), programIndex, steps[index], index, operatorEntity), Is.True);
        });

        await server.WaitRunTicks(15);
        await server.WaitAssertion(() =>
            Assert.That(autodoc.StartProgram((machine, entities.GetComponent<AutodocComponent>(machine)), programIndex, operatorEntity), Is.True));
        await server.WaitRunTicks(1500);
        await server.WaitAssertion(() =>
        {
            Assert.That(autodoc.IsActive(machine), Is.False);
            Assert.That(power.TryGetBatteryFromSlot(patient, out var installed), Is.True);
            Assert.That(installed!.Value.Owner, Is.EqualTo(replacement));
            Assert.That(entities.GetComponent<StorageComponent>(machine).Container.ContainedEntities, Does.Contain(original));
            Assert.That(entities.HasComponent<IncisionOpenComponent>(chest), Is.False);
            Assert.That(slots.TryEject(patient, "surgical_battery", operatorEntity, out _), Is.False);
        });
        await pair.CleanReturnAsync();
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task AutomatedSurgeonHandlesConcurrentLimbRemovalOrIncision(bool detach)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var autodoc = entities.System<AutodocSystem>();
        var containers = entities.System<SharedContainerSystem>();
        var map = await pair.CreateTestMap();
        EntityUid patient = default, machine = default, operatorEntity = default, part = default;
        var programIndex = 0;
        await server.WaitAssertion(() =>
        {
            (patient, machine, operatorEntity) = CreateOperatingRoom(entities, map, "MobHuman");
            var comp = entities.GetComponent<AutodocComponent>(machine);
            part = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            var program = autodoc.CreateProgram((machine, comp), "Interrupted surgery");
            Assert.That(program, Is.Not.Null);
            programIndex = program!.Value;
            Assert.That(autodoc.AddStep((machine, comp), programIndex, new SurgeryAutodocStep
            {
                Part = BodyPartType.Arm,
                Symmetry = BodyPartSymmetry.Left,
                Surgery = "SurgeryOpenIncision",
            }, 0, operatorEntity), Is.True);
            if (!detach)
                Assert.That(autodoc.AddStep((machine, comp), programIndex, new SurgeryAutodocStep
                {
                    Part = BodyPartType.Arm,
                    Symmetry = BodyPartSymmetry.Left,
                    Surgery = "SurgeryCloseIncision",
                }, 1, operatorEntity), Is.True);
        });
        await server.WaitRunTicks(15);
        await server.WaitAssertion(() =>
            Assert.That(autodoc.StartProgram((machine, entities.GetComponent<AutodocComponent>(machine)), programIndex, operatorEntity), Is.True));

        var interrupted = false;
        for (var tick = 0; tick < 200 && !interrupted; tick++)
        {
            await server.WaitRunTicks(1);
            await server.WaitAssertion(() =>
            {
                var actions = entities.GetComponent<Content.Shared.DoAfter.DoAfterComponent>(machine).DoAfters.Values;
                if (!actions.Any(action => !action.Cancelled && !action.Completed
                    && action.Args.Event is SurgeryDoAfterEvent { Step.Id: "SurgeryStepOpenIncisionScalpel" }))
                    return;
                if (detach)
                {
                    Assert.That(containers.TryGetContainingContainer(part, out var slot), Is.True);
                    Assert.That(containers.Remove(part, slot!, force: true), Is.True);
                }
                else
                {
                    var surgery = entities.System<SurgerySystem>();
                    var operation = surgery.GetSingleton("SurgeryOpenIncision")!.Value;
                    var step = surgery.GetSingleton("SurgeryStepOpenIncisionScalpel")!.Value;
                    var tool = entities.SpawnAttachedTo("Scalpel", map.GridCoords);
                    var opened = new SurgeryStepEvent(operatorEntity, patient, part, tool, operation, step, false);
                    entities.EventBus.RaiseLocalEvent(step, ref opened);
                    Assert.That(entities.HasComponent<IncisionOpenComponent>(part), Is.True);
                }
                interrupted = true;
            });
        }
        Assert.That(interrupted, Is.True);
        await server.WaitRunTicks(150);
        await server.WaitAssertion(() =>
        {
            Assert.That(autodoc.IsActive(machine), Is.False, "A removed limb or completed step must not leave the machine waiting indefinitely.");
            Assert.That(entities.GetComponent<BodyPartComponent>(part).Body, Is.EqualTo(detach ? (EntityUid?) null : patient));
            Assert.That(entities.HasComponent<IncisionOpenComponent>(part), Is.False);
        });
        await pair.CleanReturnAsync();
    }

    private static (EntityUid Patient, EntityUid Machine, EntityUid Operator) CreateOperatingRoom(
        IEntityManager entities, TestMapData map, string prototype)
    {
        var autodoc = entities.System<AutodocSystem>();
        var maps = entities.System<SharedMapSystem>();
        for (var x = 0; x < 3; x++)
            for (var y = 0; y < 3; y++)
                maps.SetTile(map.Grid.Owner, map.Grid.Comp, new Vector2i(x, y), map.Tile.Tile);
        var patient = entities.SpawnAttachedTo(prototype, map.GridCoords);
        var operatorEntity = entities.SpawnAttachedTo("MobHuman", map.GridCoords.Offset(new Vector2(0, 1)));
        foreach (var actor in new[] { patient, operatorEntity })
        {
            entities.EnsureComponent<BreathingImmunityComponent>(actor);
            entities.EnsureComponent<PressureImmunityComponent>(actor);
        }
        var machine = entities.SpawnAttachedTo("Autodoc", map.GridCoords.Offset(new Vector2(1, 0)));
        var table = entities.SpawnAttachedTo("OperatingTable", map.GridCoords);
        // The test map has no electrical network. Exercise the real procedure without unrelated power setup.
        entities.RemoveComponent<ApcPowerReceiverComponent>(machine);
        entities.EnsureComponent<SurgerySpeedModifierComponent>(machine).SpeedModifier = 20;
        var machineComp = entities.GetComponent<AutodocComponent>(machine);
        var link = new NewLinkEvent(operatorEntity, table, "OperatingTable", machine, machineComp.OperatingTablePort.Id);
        entities.EventBus.RaiseLocalEvent(machine, link);
        Assert.That(entities.System<SharedBuckleSystem>().TryBuckle(patient, operatorEntity, table), Is.True);
        Assert.That(autodoc.GetPatient((machine, machineComp)), Is.EqualTo(patient));
        entities.System<Content.Shared.Standing.StandingStateSystem>().Down(patient);
        autodoc.SetSafety((machine, machineComp), false);
        return (patient, machine, operatorEntity);
    }

}
