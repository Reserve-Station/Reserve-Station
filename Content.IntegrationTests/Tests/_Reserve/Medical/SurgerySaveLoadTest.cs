using System.Linq;
using Content.Server._Shitmed.Medical.Surgery;
using Content.Server.Body.Systems;
using Content.Server.Medical;
using Content.Server.Power.EntitySystems;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Components;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Components;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Conditions;
using Content.Shared._Shitmed.Medical.Surgery.Wounds;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Body.Components;
using Content.Shared.Body.Organ;
using Content.Shared.Body.Part;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.FixedPoint;
using Content.Shared.Power.Components;
using Content.Shared.PowerCell;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgerySaveLoadTest
{
    [TestPrototypes]
    private const string Prototypes = @"
- type: entity
  id: SurgerySaveHuman
  parent: MobHuman
  save: true
- type: entity
  id: SurgerySaveSynth
  parent: MobSynth
  save: true
- type: entity
  id: SurgerySaveIPC
  parent: MobIPC
  save: true
";

    [TestCase(false)]
    [TestCase(true)]
    public async Task OrganDamageCanStillBeRepairedAfterMapRoundTrip(bool brainDeath)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var maps = entities.System<SharedMapSystem>();
        var loader = entities.System<MapLoaderSystem>();
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var trauma = entities.System<TraumaSystem>();
        var path = new ResPath($"/SurgerySaveLoadOrganTest-{brainDeath}.yml");
        await server.WaitAssertion(() =>
        {
            maps.CreateMap(out var mapId);
            maps.CreateGridEntity(mapId);
            var patient = entities.Spawn("SurgerySaveHuman", new MapCoordinates(0, 0, mapId));
            var partType = brainDeath ? BodyPartType.Head : BodyPartType.Chest;
            var slot = brainDeath ? "brain" : "heart";
            var part = body.GetBodyChildrenOfType(patient, partType).Single().Id;
            var organ = body.GetPartOrgans(part).Single(o => o.Component.SlotId == slot);
            var damage = brainDeath ? organ.Component.IntegrityCap + 10 : FixedPoint2.New(20);
            Assert.That(trauma.TryCreateOrganDamageModifier(organ.Id, damage - 5, organ.Id, "SaveLoadDamage"), Is.True);
            Assert.That(trauma.TryCreateOrganDamageModifier(organ.Id, 5, part, "SecondDamageSource"), Is.True);
            var expectedIntegrity = FixedPoint2.Max(0, organ.Component.IntegrityCap - damage);
            Assert.That(organ.Component.OrganIntegrity, Is.EqualTo(expectedIntegrity));
            Assert.That(loader.TrySaveMap(mapId, path), Is.True);
            maps.DeleteMap(mapId);
            Assert.That(loader.TryLoadMap(path, out var loadedMap, out _), Is.True);

            var query = entities.EntityQueryEnumerator<BodyComponent>();
            patient = default;
            while (query.MoveNext(out var candidate, out _))
                if (entities.GetComponent<MetaDataComponent>(candidate).EntityPrototype?.ID == "SurgerySaveHuman")
                    patient = candidate;
            Assert.That(patient, Is.Not.EqualTo(default(EntityUid)));
            part = body.GetBodyChildrenOfType(patient, partType).Single().Id;
            organ = body.GetPartOrgans(part).Single(o => o.Component.SlotId == slot);
            Assert.That(organ.Component.Body, Is.EqualTo(patient));
            Assert.That(organ.Component.OrganIntegrity, Is.EqualTo(expectedIntegrity));
            Assert.That(organ.Component.IntegrityModifiers.ContainsKey(("SaveLoadDamage", organ.Id)), Is.True);
            Assert.That(organ.Component.IntegrityModifiers.ContainsKey(("SecondDamageSource", part)), Is.True);
            var operation = surgery.GetSingleton(brainDeath ? "SurgeryRepairBrainDamage" : "SurgeryHealOrgans")!.Value;
            var step = surgery.GetSingleton(brainDeath ? "SurgeryStepRepairBrain" : "SurgeryStepHealOrgans")!.Value;
            var check = new SurgeryValidEvent(patient, part);
            entities.EventBus.RaiseLocalEvent(operation, ref check);
            Assert.That(check.Cancelled, Is.False);
            var tool = entities.SpawnAttachedTo("Hemostat", entities.GetComponent<TransformComponent>(patient).Coordinates);
            var repair = new SurgeryStepEvent(patient, patient, part, tool, operation, step, false);
            entities.EventBus.RaiseLocalEvent(step, ref repair);
            Assert.That(organ.Component.OrganIntegrity, Is.EqualTo(organ.Component.IntegrityCap),
                "Damage must remain repairable when a saved body is reloaded.");
            Assert.That(organ.Component.IntegrityModifiers, Is.Empty);
            if (brainDeath)
                Assert.That(trauma.HasWoundableTrauma(part, TraumaSystem.Braindeath), Is.False);
            entities.DeleteEntity(loadedMap);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task WoundsAndFracturesRemainRepairableAfterMapRoundTrip()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var maps = entities.System<SharedMapSystem>();
        var loader = entities.System<MapLoaderSystem>();
        var body = entities.System<BodySystem>();
        var trauma = entities.System<TraumaSystem>();
        var wounds = entities.System<WoundSystem>();
        var surgery = entities.System<SurgerySystem>();
        var path = new ResPath("/SurgerySaveLoadWoundsTest.yml");
        await server.WaitAssertion(() =>
        {
            maps.CreateMap(out var mapId);
            maps.CreateGridEntity(mapId);
            var patient = entities.Spawn("SurgerySaveHuman", new MapCoordinates(0, 0, mapId));
            var part = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            var woundable = entities.GetComponent<WoundableComponent>(part);
            Assert.That(wounds.TryInduceWound(part, "Blunt", 6f, out var injury), Is.True);
            Assert.That(injury, Is.Not.Null);
            var savedSeverity = injury!.Value.Comp.WoundSeverityPoint;
            var savedIntegrity = woundable.WoundableIntegrity;
            var savedStatus = entities.GetComponent<TargetingComponent>(patient).BodyStatus[TargetBodyPart.LeftArm];
            Assert.That(savedStatus, Is.Not.EqualTo(WoundableSeverity.Healthy));
            var boneId = woundable.Bone.ContainedEntities.Single();
            var bone = entities.GetComponent<BoneComponent>(boneId);
            Assert.That(trauma.ApplyDamageToBone(boneId, bone.IntegrityCap - 5, bone), Is.True);
            var severity = bone.BoneSeverity;
            Assert.That(loader.TrySaveMap(mapId, path), Is.True);
            maps.DeleteMap(mapId);
            Assert.That(loader.TryLoadMap(path, out var loadedMap, out _), Is.True);

            var query = entities.EntityQueryEnumerator<BodyComponent>();
            patient = default;
            while (query.MoveNext(out var candidate, out _))
                if (entities.GetComponent<MetaDataComponent>(candidate).EntityPrototype?.ID == "SurgerySaveHuman")
                    patient = candidate;
            Assert.That(patient, Is.Not.EqualTo(default(EntityUid)));
            part = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            woundable = entities.GetComponent<WoundableComponent>(part);
            bone = entities.GetComponent<BoneComponent>(woundable.Bone.ContainedEntities.Single());
            var loadedWound = entities.GetComponent<WoundComponent>(woundable.Wounds.ContainedEntities.Single());
            Assert.Multiple(() =>
            {
                Assert.That(loadedWound.HoldingWoundable, Is.EqualTo(part));
                Assert.That(loadedWound.WoundSeverityPoint, Is.EqualTo(savedSeverity));
                Assert.That(woundable.WoundableIntegrity, Is.EqualTo(savedIntegrity));
                Assert.That(entities.GetComponent<TargetingComponent>(patient).BodyStatus[TargetBodyPart.LeftArm], Is.EqualTo(savedStatus),
                    "The body doll must retain the saved limb damage.");
                Assert.That(bone.BoneWoundable, Is.EqualTo(part));
                Assert.That(bone.BoneIntegrity, Is.EqualTo(FixedPoint2.New(5)));
                Assert.That(bone.BoneSeverity, Is.EqualTo(severity));
            });
            var mend = surgery.GetSingleton("SurgeryStepMendBones")!.Value;
            var operation = surgery.GetSingleton("SurgeryMendBones")!.Value;
            var tool = entities.SpawnAttachedTo("BoneGel", entities.GetComponent<TransformComponent>(patient).Coordinates);
            for (var i = 0; i < 10 && bone.BoneIntegrity < bone.IntegrityCap; i++)
            {
                var repair = new SurgeryStepEvent(patient, patient, part, tool, operation, mend, false);
                entities.EventBus.RaiseLocalEvent(mend, ref repair);
            }
            Assert.That(bone.BoneIntegrity, Is.EqualTo(bone.IntegrityCap));
            wounds.TryHealWoundsOnWoundable(part, 100, out _, ignoreMultipliers: true, ignoreBlockers: true);
            Assert.That(woundable.WoundableIntegrity, Is.EqualTo(woundable.IntegrityCap));
            Assert.That(entities.GetComponent<TargetingComponent>(patient).BodyStatus[TargetBodyPart.LeftArm], Is.EqualTo(WoundableSeverity.Healthy));
            entities.DeleteEntity(loadedMap);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task MissingHandAndItsTraumaSurviveMapRoundTrip()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var maps = entities.System<SharedMapSystem>();
        var loader = entities.System<MapLoaderSystem>();
        var body = entities.System<BodySystem>();
        var trauma = entities.System<TraumaSystem>();
        var wounds = entities.System<WoundSystem>();
        var surgery = entities.System<SurgerySystem>();
        var path = new ResPath("/SurgerySaveLoadDismembermentTest.yml");
        await server.WaitAssertion(() =>
        {
            maps.CreateMap(out var mapId);
            maps.CreateGridEntity(mapId);
            var patient = entities.Spawn("SurgerySaveHuman", new MapCoordinates(0, 0, mapId));
            var arm = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            var hand = body.GetBodyChildrenOfType(patient, BodyPartType.Hand, symmetry: BodyPartSymmetry.Left).Single().Id;
            Assert.That(trauma.TryInflictTrauma((hand, entities.GetComponent<WoundableComponent>(hand)), TraumaSystem.Dismemberment, 15), Is.True);
            Assert.That(trauma.TryGetWoundableTrauma(arm, out var savedTraumas, TraumaSystem.Dismemberment), Is.True);
            var savedTrauma = savedTraumas!.Single().Comp;
            Assert.That(savedTrauma.TargetType, Is.EqualTo((BodyPartType.Hand, BodyPartSymmetry.Left)));
            Assert.That(body.TryGetRootPart(patient, out var root), Is.True);
            var count = wounds.GetAllWoundableChildren(root!.Value.Owner).Count();
            Assert.That(loader.TrySaveMap(mapId, path), Is.True);
            maps.DeleteMap(mapId);
            Assert.That(loader.TryLoadMap(path, out var loadedMap, out _), Is.True);

            var query = entities.EntityQueryEnumerator<BodyComponent>();
            patient = default;
            while (query.MoveNext(out var candidate, out _))
                if (entities.GetComponent<MetaDataComponent>(candidate).EntityPrototype?.ID == "SurgerySaveHuman")
                    patient = candidate;
            Assert.That(patient, Is.Not.EqualTo(default(EntityUid)));
            arm = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            Assert.That(body.GetBodyChildrenOfType(patient, BodyPartType.Hand, symmetry: BodyPartSymmetry.Left), Is.Empty);
            Assert.That(body.TryGetRootPart(patient, out root), Is.True);
            Assert.That(wounds.GetAllWoundableChildren(root!.Value.Owner).Count(), Is.EqualTo(count));
            Assert.That(entities.GetComponent<WoundableComponent>(arm).RootWoundable, Is.EqualTo(root.Value.Owner));
            Assert.That(trauma.TryGetWoundableTrauma(arm, out var loadedTraumas, TraumaSystem.Dismemberment), Is.True);
            var stumpTrauma = loadedTraumas!.Single().Comp;
            Assert.That(stumpTrauma.TargetType, Is.EqualTo((BodyPartType.Hand, BodyPartSymmetry.Left)));
            Assert.That(stumpTrauma.HoldingWoundable, Is.EqualTo(arm));
            Assert.That(entities.GetComponent<TargetingComponent>(patient).BodyStatus[TargetBodyPart.LeftHand], Is.EqualTo(WoundableSeverity.Severed));

            var operation = surgery.GetSingleton("SurgeryFixDismemberment")!.Value;
            var step = surgery.GetSingleton("SurgeryStepSealDismembermentWound")!.Value;
            var tool = entities.SpawnAttachedTo("MedicalStitches", entities.GetComponent<TransformComponent>(patient).Coordinates);
            var repair = new SurgeryStepEvent(patient, patient, arm, tool, operation, step, false);
            entities.EventBus.RaiseLocalEvent(step, ref repair);
            Assert.That(trauma.HasWoundableTrauma(arm, TraumaSystem.Dismemberment), Is.False);
            entities.DeleteEntity(loadedMap);
        });
        await pair.CleanReturnAsync();
    }

    [TestCase("SurgerySaveSynth")]
    [TestCase("SurgerySaveIPC")]
    public async Task InstalledBatteryAndChargeSurviveMapRoundTrip(string prototype)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var maps = entities.System<SharedMapSystem>();
        var loader = entities.System<MapLoaderSystem>();
        var power = entities.System<PowerCellSystem>();
        var slots = entities.System<ItemSlotsSystem>();
        var batteries = entities.System<BatterySystem>();
        var path = new ResPath($"/{prototype}BatteryRoundTrip.yml");
        await server.WaitAssertion(() =>
        {
            maps.CreateMap(out var mapId);
            maps.CreateGridEntity(mapId);
            var patient = entities.Spawn(prototype, new MapCoordinates(0, 0, mapId));
            // Isolate surgical power storage from the unrelated IPC MIDI action container load bug.
            if (entities.HasComponent<Content.Shared._DV.Harpy.HarpySingerComponent>(patient))
                entities.RemoveComponent<Content.Shared._DV.Harpy.HarpySingerComponent>(patient);
            Assert.That(slots.TryGetSlot(patient, "surgical_battery", out var slot), Is.True);
            slots.SetLock(patient, slot!, false);
            Assert.That(slots.TryEject(patient, "surgical_battery", patient, out var oldCell), Is.True);
            var replacement = entities.SpawnAttachedTo("PowerCellHyper", entities.GetComponent<TransformComponent>(patient).Coordinates);
            Assert.That(slots.TryInsert(patient, slot!, replacement, patient), Is.True);
            slots.SetLock(patient, slot!, true);
            batteries.SetCharge(replacement, 217);
            Assert.That(loader.TrySaveMap(mapId, path), Is.True);
            maps.DeleteMap(mapId);
            Assert.That(loader.TryLoadMap(path, out var loadedMap, out _), Is.True);

            var query = entities.EntityQueryEnumerator<BodyComponent>();
            patient = default;
            while (query.MoveNext(out var candidate, out _))
                if (entities.GetComponent<MetaDataComponent>(candidate).EntityPrototype?.ID == prototype)
                    patient = candidate;
            Assert.That(patient, Is.Not.EqualTo(default(EntityUid)));
            Assert.That(power.TryGetBatteryFromSlot(patient, out var installed), Is.True);
            Assert.That(entities.GetComponent<MetaDataComponent>(installed!.Value.Owner).EntityPrototype?.ID, Is.EqualTo("PowerCellHyper"));
            Assert.That(batteries.GetCharge(installed.Value.Owner), Is.EqualTo(217).Within(1));
            Assert.That(slots.TryGetSlot(patient, "surgical_battery", out slot), Is.True);
            Assert.That(slot!.Locked, Is.True);
            Assert.That(slots.TryEject(patient, "surgical_battery", patient, out _), Is.False);
            var scan = entities.System<HealthAnalyzerSystem>().FetchSurgicalBatteryData(patient);
            Assert.That(scan, Is.Not.Null);
            Assert.That(scan!.Value.ConditionPercent, Is.EqualTo(FixedPoint2.New(100)));
            entities.DeleteEntity(loadedMap);
        });
        await pair.CleanReturnAsync();
    }
}
