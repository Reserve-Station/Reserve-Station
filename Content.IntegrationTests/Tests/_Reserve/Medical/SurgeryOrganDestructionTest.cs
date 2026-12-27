using System.Collections.Generic;
using System.Linq;
using Content.Server._Shitmed.Medical.Surgery;
using Content.Server.Body.Systems;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._Shitmed.Body.Organ;
using Content.Shared._Shitmed.Medical.Surgery.Conditions;
using Content.Shared._Shitmed.Medical.Surgery.Consciousness.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Traumas;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Systems;
using Content.Shared.Body.Components;
using Content.Shared.Body.Organ;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.Humanoid.Prototypes;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgeryOrganDestructionTest
{
    [Test]
    public async Task DestroyedBrainUsesDedicatedRepairRatherThanOrdinaryOrganHealing()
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
            var patient = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var doctor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var head = body.GetBodyChildrenOfType(patient, BodyPartType.Head).Single().Id;
            var brain = body.GetPartOrgans(head).Single(o => o.Component.SlotId == "brain");
            var eyes = body.GetPartOrgans(head).Single(o => o.Component.SlotId == "eyes");
            var ordinary = surgery.GetSingleton("SurgeryHealOrgans")!.Value;
            var dedicated = surgery.GetSingleton("SurgeryRepairBrainDamage")!.Value;

            Assert.That(trauma.TryCreateOrganDamageModifier(brain.Id, brain.Component.IntegrityCap + 10, brain.Id, "DestructionTest"), Is.True);
            Assert.That(brain.Component.OrganSeverity, Is.EqualTo(OrganSeverity.Destroyed));
            Assert.That(brain.Component.Body, Is.EqualTo(patient), "A dead brain is intentionally retained for brain repair.");
            Assert.That(trauma.HasWoundableTrauma(head, TraumaSystem.Braindeath), Is.True);
            Assert.That(Valid(dedicated), Is.True);
            Assert.That(Valid(ordinary), Is.False, "A dead brain must not unlock an unrelated ordinary organ treatment.");

            Assert.That(trauma.TryCreateOrganDamageModifier(eyes.Id, 15, eyes.Id, "EyeDamageTest"), Is.True);
            Assert.That(Valid(ordinary), Is.True);
            Step(ordinary, "SurgeryStepHealOrgans");
            Assert.That(eyes.Component.OrganIntegrity, Is.EqualTo(eyes.Component.IntegrityCap));
            Assert.That(brain.Component.OrganIntegrity, Is.EqualTo(Content.Shared.FixedPoint.FixedPoint2.Zero));
            Assert.That(Valid(ordinary), Is.False);
            Assert.That(Valid(dedicated), Is.True);

            Step(dedicated, "SurgeryStepRepairBrain");
            Assert.That(brain.Component.OrganIntegrity, Is.EqualTo(brain.Component.IntegrityCap));
            Assert.That(trauma.HasWoundableTrauma(head, TraumaSystem.Braindeath), Is.False);
            Assert.That(Valid(dedicated), Is.False);
            Assert.That(Valid(ordinary), Is.False);

            bool Valid(EntityUid operation)
            {
                var ev = new SurgeryValidEvent(patient, head);
                entities.EventBus.RaiseLocalEvent(operation, ref ev);
                return !ev.Cancelled;
            }

            void Step(EntityUid operation, EntProtoId stepId)
            {
                var step = surgery.GetSingleton(stepId)!.Value;
                var tool = entities.SpawnAttachedTo("Hemostat", map.GridCoords);
                var ev = new SurgeryStepEvent(doctor, patient, head, tool, operation, step, false);
                entities.EventBus.RaiseLocalEvent(step, ref ev);
            }
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task RemovableOrgansDestroyedAndReplacedAcrossSpecies()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var body = entities.System<BodySystem>();
        var containers = entities.System<SharedContainerSystem>();
        var surgery = entities.System<SurgerySystem>();
        var trauma = entities.System<TraumaSystem>();
        var map = await pair.CreateTestMap();
        var destroyed = new List<EntityUid>();
        var races = new List<string>();

        await server.WaitAssertion(() =>
        {
            var heal = surgery.GetSingleton("SurgeryHealOrgans")!.Value;

            foreach (var race in prototypes.EnumeratePrototypes<SpeciesPrototype>().OrderBy(s => s.ID))
            {
                var patient = entities.SpawnAttachedTo(race.Prototype, map.GridCoords);
                if (!entities.HasComponent<BodyComponent>(patient) || !entities.HasComponent<SurgeryTargetComponent>(patient))
                    continue;

                var countBefore = destroyed.Count;
                foreach (var part in body.GetBodyChildren(patient).Select(p => p.Id).ToArray())
                {
                    var partComp = entities.GetComponent<BodyPartComponent>(part);
                    foreach (var organ in body.GetPartOrgans(part).ToArray())
                    {
                        if (organ.Component.Indestructible || !organ.Component.Removable || organ.Component.IntegrityCap <= 10
                            || entities.GetComponent<MetaDataComponent>(organ.Id).EntityPrototype is not { } prototype)
                            continue;

                        var label = $"{race.ID}/{prototype.ID}";
                        var slot = partComp.Organs.Keys.Single(id =>
                            containers.TryGetContainer(part, SharedBodySystem.GetOrganContainerId(id), out var container)
                            && container.ContainedEntities.Contains(organ.Id));

                        Assert.That(trauma.TryCreateOrganDamageModifier(organ.Id, organ.Component.IntegrityCap + 10, organ.Id, "DestructionTest"), Is.True, label);
                        Assert.That(body.GetPartOrgans(part).Any(o => o.Id == organ.Id), Is.False, $"Destroyed organ still attached: {label}");
                        Assert.That(organ.Component.Body, Is.Null, label);
                        Assert.That(Valid(patient, part), Is.False, $"Missing organ offered phantom healing: {label}");
                        destroyed.Add(organ.Id);

                        var replacement = entities.SpawnAttachedTo(prototype.ID, map.GridCoords);
                        var replacementComp = entities.GetComponent<OrganComponent>(replacement);
                        Assert.That(trauma.TryCreateOrganDamageModifier(replacement, 10, replacement, "TransplantDamageTest"), Is.True, label);
                        Assert.That(body.InsertOrgan(part, replacement, slot), Is.True, $"Reinsert organ: {label}");
                        Assert.That(replacementComp.Body, Is.EqualTo(patient), label);
                        Assert.That(Valid(patient, part), Is.True, $"Damaged replacement not offered: {label}");
                        Assert.That(trauma.TryRemoveOrganDamageModifier(replacement, replacement, "TransplantDamageTest", replacementComp), Is.True, label);
                        Assert.That(Valid(patient, part), Is.False, $"Healthy replacement offered healing: {label}");
                    }
                }

                if (destroyed.Count > countBefore)
                    races.Add(race.ID);
            }

            bool Valid(EntityUid patient, EntityUid part)
            {
                var ev = new SurgeryValidEvent(patient, part);
                entities.EventBus.RaiseLocalEvent(heal, ref ev);
                return !ev.Cancelled;
            }
        });

        await server.WaitRunTicks(2);
        await server.WaitAssertion(() =>
        {
            foreach (var organ in destroyed)
                Assert.That(entities.EntityExists(organ), Is.False, "A destroyed organ survived in the world.");
        });
        Assert.That(destroyed.Count, Is.GreaterThanOrEqualTo(100));
        TestContext.Out.WriteLine($"Destroyed and replaced organs={destroyed.Count}, species ({races.Count})={string.Join(", ", races)}");
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task MissingHeartDoesNotPreventHealingLungsOrTransplantingNewHeart()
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
            var patient = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var doctor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var chest = body.GetBodyChildrenOfType(patient, BodyPartType.Chest).Single().Id;
            var heart = body.GetPartOrgans(chest).Single(o => o.Component.SlotId == "heart");
            var lungs = body.GetPartOrgans(chest).Single(o => o.Component.SlotId == "lungs");
            var heal = surgery.GetSingleton("SurgeryHealOrgans")!.Value;
            var insert = surgery.GetSingleton("SurgeryInsertHeart")!.Value;
            var remove = surgery.GetSingleton("SurgeryRemoveHeart")!.Value;

            Assert.That(trauma.TryCreateOrganDamageModifier(heart.Id, heart.Component.IntegrityCap + 10, heart.Id, "DestructionTest"), Is.True);
            Assert.That(heart.Component.Body, Is.Null);
            Assert.That(Valid(heal), Is.False);
            Assert.That(Valid(insert), Is.True);
            Assert.That(Valid(remove), Is.False);

            Assert.That(trauma.TryCreateOrganDamageModifier(lungs.Id, 20, lungs.Id, "LungDamageTest"), Is.True);
            Assert.That(Valid(heal), Is.True);
            Step(heal, "SurgeryStepHealOrgans", entities.SpawnAttachedTo("Hemostat", map.GridCoords));
            Assert.That(lungs.Component.OrganIntegrity, Is.EqualTo(lungs.Component.IntegrityCap));
            Assert.That(Valid(heal), Is.False);
            Assert.That(Valid(insert), Is.True);

            var transplanted = entities.SpawnAttachedTo("OrganGoliathHeart", map.GridCoords);
            Step(insert, "SurgeryStepInsertHeart", transplanted);
            Step(insert, "SurgeryStepSealOrganWound", entities.SpawnAttachedTo("Cautery", map.GridCoords));
            Assert.That(entities.GetComponent<OrganComponent>(transplanted).Body, Is.EqualTo(patient));
            Assert.That(Valid(heal), Is.False);
            Assert.That(Valid(insert), Is.False);
            Assert.That(Valid(remove), Is.True);

            bool Valid(EntityUid operation)
            {
                var ev = new SurgeryValidEvent(patient, chest);
                entities.EventBus.RaiseLocalEvent(operation, ref ev);
                return !ev.Cancelled;
            }

            void Step(EntityUid operation, EntProtoId stepId, EntityUid tool)
            {
                var step = surgery.GetSingleton(stepId)!.Value;
                var ev = new SurgeryStepEvent(doctor, patient, chest, tool, operation, step, false);
                entities.EventBus.RaiseLocalEvent(step, ref ev);
            }
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task RemovedBrainNoLongerActsAsTheDonorsNerveSystem()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var consciousness = entities.System<ConsciousnessSystem>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var patient = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var head = body.GetBodyChildrenOfType(patient, BodyPartType.Head).Single().Id;
            var brain = body.GetPartOrgans(head).Single(o => o.Component.SlotId == "brain");
            Assert.That(consciousness.TryGetNerveSystem(patient, out var before), Is.True);
            Assert.That(before!.Value.Owner, Is.EqualTo(brain.Id));
            body.RemoveOrgan(brain.Id, brain.Component);
            Assert.That(brain.Component.Body, Is.Null);
            Assert.That(consciousness.TryGetNerveSystem(patient, out _), Is.False, "A removed but intact brain still controls the donor's nerves.");
            var newBrain = entities.SpawnAttachedTo("OrganHumanBrain", map.GridCoords);
            Assert.That(body.InsertOrgan(head, newBrain, "brain"), Is.True);
            Assert.That(consciousness.TryGetNerveSystem(patient, out var after), Is.True);
            Assert.That(after!.Value.Owner, Is.EqualTo(newBrain));
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task BrainDeathFollowsDamagedBrainRatherThanDonorHead()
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
            var donor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var receiver = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var donorHead = body.GetBodyChildrenOfType(donor, BodyPartType.Head).Single().Id;
            var receiverHead = body.GetBodyChildrenOfType(receiver, BodyPartType.Head).Single().Id;
            var deadBrain = body.GetPartOrgans(donorHead).Single(o => o.Component.SlotId == "brain");
            var healthyBrain = body.GetPartOrgans(receiverHead).Single(o => o.Component.SlotId == "brain");
            var dedicated = surgery.GetSingleton("SurgeryRepairBrainDamage")!.Value;
            var ordinary = surgery.GetSingleton("SurgeryHealOrgans")!.Value;

            Assert.That(trauma.TryCreateOrganDamageModifier(deadBrain.Id, deadBrain.Component.IntegrityCap + 10, deadBrain.Id, "DestructionTest"), Is.True);
            Assert.That(entities.HasComponent<DebrainedComponent>(donor), Is.True);
            body.RemoveOrgan(deadBrain.Id, deadBrain.Component);
            Assert.That(Valid(donor, donorHead, dedicated), Is.False, "Cannot repair a brain that is no longer present.");
            Assert.That(entities.HasComponent<DebrainedComponent>(donor), Is.True, "A body without a brain still cannot revive.");
            body.RemoveOrgan(healthyBrain.Id, healthyBrain.Component);
            Assert.That(body.InsertOrgan(donorHead, healthyBrain.Id, "brain"), Is.True);
            Assert.That(Valid(donor, donorHead, dedicated), Is.False, "Do not offer repair for the previous brain after a healthy transplant.");
            Assert.That(entities.HasComponent<DebrainedComponent>(donor), Is.False);
            Assert.That(body.InsertOrgan(receiverHead, deadBrain.Id, "brain"), Is.True);
            Assert.That(entities.HasComponent<DebrainedComponent>(receiver), Is.True, "A destroyed brain cannot make its new body functional.");
            Assert.That(Valid(receiver, receiverHead, dedicated), Is.True);
            Assert.That(Valid(receiver, receiverHead, ordinary), Is.False);
            var step = surgery.GetSingleton("SurgeryStepRepairBrain")!.Value;
            var tool = entities.SpawnAttachedTo("Hemostat", map.GridCoords);
            var ev = new SurgeryStepEvent(donor, receiver, receiverHead, tool, dedicated, step, false);
            entities.EventBus.RaiseLocalEvent(step, ref ev);
            Assert.That(deadBrain.Component.OrganIntegrity, Is.EqualTo(deadBrain.Component.IntegrityCap));
            Assert.That(entities.HasComponent<DebrainedComponent>(receiver), Is.False);
            Assert.That(Valid(receiver, receiverHead, dedicated), Is.False);

            bool Valid(EntityUid patient, EntityUid head, EntityUid operation)
            {
                var check = new SurgeryValidEvent(patient, head);
                entities.EventBus.RaiseLocalEvent(operation, ref check);
                return !check.Cancelled;
            }
        });

        await pair.CleanReturnAsync();
    }
}