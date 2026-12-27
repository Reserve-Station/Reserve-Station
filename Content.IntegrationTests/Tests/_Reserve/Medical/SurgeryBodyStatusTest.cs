using System.Collections.Generic;
using System.Linq;
using Content.Server.Atmos.Components;
using Content.Server.Body.Systems;
using Content.Shared._Shitmed.Body.Components;
using Content.Shared._Shitmed.Medical.Surgery.Pain.Components;
using Content.Shared._Shitmed.Medical.Surgery.Pain.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Wounds;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Components;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Systems;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgeryBodyStatusTest
{
    [Test]
    public async Task HealthyBodyDollMatchesEveryPresentBodyPart()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var wounds = entities.System<WoundSystem>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var map = await pair.CreateTestMap();
        var patients = new List<(string Species, EntityUid Patient)>();
        await server.WaitAssertion(() =>
        {
            foreach (var species in prototypes.EnumeratePrototypes<SpeciesPrototype>())
            {
                var patient = entities.SpawnAttachedTo(species.Prototype, map.GridCoords);
                if (!entities.HasComponent<TargetingComponent>(patient))
                    continue;
                entities.EnsureComponent<BreathingImmunityComponent>(patient);
                entities.EnsureComponent<PressureImmunityComponent>(patient);
                patients.Add((species.ID, patient));
            }
        });
        await server.WaitRunTicks(60);
        await server.WaitAssertion(() =>
        {
            var failures = new List<string>();
            var count = 0;
            foreach (var (species, patient) in patients)
            {
                var computed = wounds.GetWoundableStatesOnBodyPainFeels(patient);
                var status = entities.GetComponent<TargetingComponent>(patient).BodyStatus;
                foreach (var (id, part) in body.GetBodyChildren(patient))
                {
                    var target = body.GetTargetBodyPart(part);
                    if (!computed.ContainsKey(target) || !entities.TryGetComponent<WoundableComponent>(id, out var woundable))
                        continue;
                    if (woundable.WoundableIntegrity != woundable.IntegrityCap)
                    {
                        TestContext.Out.WriteLine($"Actual damage: {species}/{target}: {woundable.WoundableIntegrity}/{woundable.IntegrityCap}");
                        continue;
                    }
                    count++;
                    if (computed[target] != WoundableSeverity.Healthy || status[target] != WoundableSeverity.Healthy)
                    {
                        var feels = entities.TryGetComponent<NerveComponent>(id, out var nerve) ? nerve.PainFeels.ToString() : "no nerve";
                        failures.Add($"{species}/{target}: integrity={woundable.WoundableIntegrity}/{woundable.IntegrityCap}, feels={feels}, query={computed[target]}, replicated={status[target]}");
                    }
                }
            }
            TestContext.Out.WriteLine($"Healthy parts examined: {count}, species: {patients.Count}");
            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        });
        await pair.CleanReturnAsync();
    }

    [TestCase("MobHuman")]
    [TestCase("MobSynth")]
    public async Task ReducedPainDoesNotReportInjuryOnHealthyLimb(string prototype)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var wounds = entities.System<WoundSystem>();
        var pain = entities.System<PainSystem>();
        var map = await pair.CreateTestMap();
        await server.WaitAssertion(() =>
        {
            var patient = entities.SpawnAttachedTo(prototype, map.GridCoords);
            var arm = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            var woundable = entities.GetComponent<WoundableComponent>(arm);
            var nerve = entities.GetComponent<NerveComponent>(arm);
            var status = entities.GetComponent<TargetingComponent>(patient);
            Assert.That(woundable.WoundableIntegrity, Is.EqualTo(woundable.IntegrityCap));
            Assert.That(pain.TryAddPainFeelsModifier(patient, "BodyDollTest", arm, -0.25f), Is.True);
            Assert.That(nerve.PainFeels.Float(), Is.LessThan(1f));
            Assert.That(wounds.GetWoundableStatesOnBodyPainFeels(patient)[TargetBodyPart.LeftArm], Is.EqualTo(WoundableSeverity.Healthy));
            Assert.That(status.BodyStatus[TargetBodyPart.LeftArm], Is.EqualTo(WoundableSeverity.Healthy));
            Assert.That(pain.TryRemovePainFeelsModifier(patient, "BodyDollTest", arm), Is.True);
            Assert.That(wounds.TryInduceWound(arm, "Blunt", 15, out _), Is.True);
            Assert.That(wounds.GetWoundableStatesOnBodyPainFeels(patient)[TargetBodyPart.LeftArm], Is.Not.EqualTo(WoundableSeverity.Healthy));
            Assert.That(status.BodyStatus[TargetBodyPart.LeftArm], Is.Not.EqualTo(WoundableSeverity.Healthy));
            wounds.TryHealWoundsOnWoundable(arm, 100, out _, ignoreMultipliers: true, ignoreBlockers: true);
            Assert.That(woundable.WoundableIntegrity, Is.EqualTo(woundable.IntegrityCap));
            Assert.That(status.BodyStatus[TargetBodyPart.LeftArm], Is.EqualTo(WoundableSeverity.Healthy));
        });
        await pair.CleanReturnAsync();
    }

    [TestCase("MobHuman")]
    [TestCase("MobSynth")]
    public async Task LimbRemovalAndReattachmentUpdateBothArmAndHand(string prototype)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var containers = entities.System<SharedContainerSystem>();
        var map = await pair.CreateTestMap();
        EntityUid patient = default, arm = default;
        BaseContainer container = null;
        await server.WaitAssertion(() =>
        {
            patient = entities.SpawnAttachedTo(prototype, map.GridCoords);
            entities.EnsureComponent<BreathingImmunityComponent>(patient);
            entities.EnsureComponent<PressureImmunityComponent>(patient);
            arm = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            Assert.That(containers.TryGetContainingContainer(arm, out container), Is.True);
            Assert.That(containers.Remove(arm, container!, force: true), Is.True);
        });
        await server.WaitRunTicks(3);
        await server.WaitAssertion(() =>
        {
            var status = entities.GetComponent<TargetingComponent>(patient);
            Assert.That(status.BodyStatus[TargetBodyPart.LeftArm], Is.EqualTo(WoundableSeverity.Severed));
            Assert.That(status.BodyStatus[TargetBodyPart.LeftHand], Is.EqualTo(WoundableSeverity.Severed));
            Assert.That(containers.Insert(arm, container!), Is.True);
        });
        await server.WaitRunTicks(3);
        await server.WaitAssertion(() =>
        {
            var status = entities.GetComponent<TargetingComponent>(patient);
            Assert.That(status.BodyStatus[TargetBodyPart.LeftArm], Is.EqualTo(WoundableSeverity.Healthy));
            Assert.That(status.BodyStatus[TargetBodyPart.LeftHand], Is.EqualTo(WoundableSeverity.Healthy));
        });
        await pair.CleanReturnAsync();
    }

    [TestCase("MobHuman")]
    [TestCase("MobSynth")]
    [TestCase("MobIPC")]
    [TestCase("MobSlimePerson")]
    public async Task RepeatedSurgicalAmputationPreservesRepairableHand(string prototype)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var containers = entities.System<SharedContainerSystem>();
        var wounds = entities.System<WoundSystem>();
        var map = await pair.CreateTestMap();
        await server.WaitAssertion(() =>
        {
            var patient = entities.SpawnAttachedTo(prototype, map.GridCoords);
            var arm = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            var hand = body.GetBodyChildrenOfType(patient, BodyPartType.Hand, symmetry: BodyPartSymmetry.Left).Single().Id;
            var handComp = entities.GetComponent<WoundableComponent>(hand);
            var status = entities.GetComponent<TargetingComponent>(patient);
            Assert.That(containers.TryGetContainingContainer(hand, out var slot), Is.True);
            for (var cycle = 0; cycle < 3; cycle++)
            {
                Assert.That(wounds.TryInduceWound(hand, "Blunt", 8, out _), Is.True);
                Assert.That(handComp.WoundableIntegrity, Is.LessThan(handComp.IntegrityCap));
                wounds.AmputateWoundableSafely(arm, hand, handComp, amputateChildrenSafely: true);
                Assert.That(entities.GetComponent<BodyPartComponent>(hand).Body, Is.Null);
                Assert.That(status.BodyStatus[TargetBodyPart.LeftHand], Is.EqualTo(WoundableSeverity.Severed));
                Assert.That(containers.Insert(hand, slot!), Is.True);
                Assert.That(entities.GetComponent<BodyPartComponent>(hand).Body, Is.EqualTo(patient));
                Assert.That(handComp.WoundableSeverity, Is.Not.EqualTo(WoundableSeverity.Severed));
                Assert.That(status.BodyStatus[TargetBodyPart.LeftHand], Is.Not.EqualTo(WoundableSeverity.Severed));
                wounds.TryHealWoundsOnWoundable(hand, 100, out _, ignoreMultipliers: true, ignoreBlockers: true);
                Assert.That(handComp.WoundableIntegrity, Is.EqualTo(handComp.IntegrityCap));
                Assert.That(status.BodyStatus[TargetBodyPart.LeftHand], Is.EqualTo(WoundableSeverity.Healthy));
            }
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ExtraArmsDoNotHideDamageToTheOtherArm()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var wounds = entities.System<WoundSystem>();
        var damage = entities.System<DamageableSystem>();
        var map = await pair.CreateTestMap();
        await server.WaitAssertion(() =>
        {
            var patient = entities.SpawnAttachedTo("MobOrangeExperiment", map.GridCoords);
            var arms = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Select(p => p.Id).ToArray();
            Assert.That(arms, Has.Length.EqualTo(2));
            var status = entities.GetComponent<TargetingComponent>(patient);
            foreach (var arm in arms)
            {
                var hit = new DamageSpecifier();
                hit.DamageDict["Blunt"] = 5;
                damage.TryChangeDamage(arm, hit, ignoreResistances: true);
                Assert.That(entities.GetComponent<WoundableComponent>(arm).WoundableIntegrity, Is.LessThan(entities.GetComponent<WoundableComponent>(arm).IntegrityCap));
                Assert.That(wounds.GetWoundableStatesOnBodyPainFeels(patient)[TargetBodyPart.LeftArm], Is.Not.EqualTo(WoundableSeverity.Healthy));
                Assert.That(status.BodyStatus[TargetBodyPart.LeftArm], Is.Not.EqualTo(WoundableSeverity.Healthy));
                Assert.That(wounds.GetDamageableStatesOnBody(patient)[TargetBodyPart.LeftArm], Is.Not.EqualTo(WoundableSeverity.Healthy));
                hit.DamageDict["Blunt"] = -100;
                damage.TryChangeDamage(arm, hit, ignoreResistances: true, ignoreBlockers: true);
                wounds.TryHealWoundsOnWoundable(arm, 100, out _, ignoreMultipliers: true, ignoreBlockers: true);
                var repaired = entities.GetComponent<WoundableComponent>(arm);
                Assert.That(repaired.WoundableIntegrity, Is.EqualTo(repaired.IntegrityCap));
                Assert.That(status.BodyStatus[TargetBodyPart.LeftArm], Is.EqualTo(WoundableSeverity.Healthy));
            }
        });
        await pair.CleanReturnAsync();
    }

    [TestCase("MobHuman")]
    [TestCase("MobSynth")]
    public async Task RevivalRecalculatesBodyDollWithoutErasingRemainingDamage(string prototype)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var wounds = entities.System<WoundSystem>();
        var mobs = entities.System<MobStateSystem>();
        var map = await pair.CreateTestMap();
        await server.WaitAssertion(() =>
        {
            var patient = entities.SpawnAttachedTo(prototype, map.GridCoords);
            var arm = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            var status = entities.GetComponent<TargetingComponent>(patient);
            Assert.That(wounds.TryInduceWound(arm, "Blunt", 15, out _), Is.True);
            Assert.That(status.BodyStatus[TargetBodyPart.LeftArm], Is.Not.EqualTo(WoundableSeverity.Healthy));
            mobs.ChangeMobState(patient, MobState.Dead);
            Assert.That(status.BodyStatus.Values, Is.All.EqualTo(WoundableSeverity.Severed));
            mobs.ChangeMobState(patient, MobState.Alive);
            Assert.That(status.BodyStatus[TargetBodyPart.RightArm], Is.EqualTo(WoundableSeverity.Healthy));
            Assert.That(status.BodyStatus[TargetBodyPart.LeftArm], Is.Not.EqualTo(WoundableSeverity.Healthy));
            Assert.That(status.BodyStatus[TargetBodyPart.LeftArm], Is.Not.EqualTo(WoundableSeverity.Severed));
            wounds.TryHealWoundsOnWoundable(arm, 100, out _, ignoreMultipliers: true, ignoreBlockers: true);
            Assert.That(status.BodyStatus[TargetBodyPart.LeftArm], Is.EqualTo(WoundableSeverity.Healthy));
        });
        await pair.CleanReturnAsync();
    }
}
