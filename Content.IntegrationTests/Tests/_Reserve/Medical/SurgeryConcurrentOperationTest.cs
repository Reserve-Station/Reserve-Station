using System.Linq;
using Content.Server._Shitmed.Medical.Surgery;
using Content.Server.Atmos.Components;
using Content.Server.Body.Systems;
using Content.Shared._Shitmed.Body.Components;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._Shitmed.Medical.Surgery.Consciousness.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Pain.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Steps.Parts;
using Content.Shared.Body.Part;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Standing;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgeryConcurrentOperationTest
{
    [Test]
    public async Task SimultaneousDoctorsDoNotRepeatCompletedIncision()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var hands = entities.System<SharedHandsSystem>();
        var consciousness = entities.System<ConsciousnessSystem>();
        var pain = entities.System<PainSystem>();
        var map = await pair.CreateTestMap();
        EntityUid single = default, doublePatient = default, firstPart = default, secondPart = default;
        await server.WaitAssertion(() =>
        {
            single = SpawnActor();
            doublePatient = SpawnActor();
            entities.System<StandingStateSystem>().Down(single);
            entities.System<StandingStateSystem>().Down(doublePatient);
            firstPart = body.GetBodyChildrenOfType(single, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            secondPart = body.GetBodyChildrenOfType(doublePatient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            Start(single, firstPart);
            Start(doublePatient, secondPart);
            Start(doublePatient, secondPart);

            EntityUid SpawnActor()
            {
                var actor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
                entities.EnsureComponent<BreathingImmunityComponent>(actor);
                entities.EnsureComponent<PressureImmunityComponent>(actor);
                return actor;
            }

            void Start(EntityUid patient, EntityUid part)
            {
                var doctor = SpawnActor();
                entities.EnsureComponent<SurgerySpeedModifierComponent>(doctor).SpeedModifier = 20;
                var scalpel = entities.SpawnAttachedTo("Scalpel", map.GridCoords);
                Assert.That(hands.TryPickup(doctor, scalpel), Is.True);
                Assert.That(surgery.TryDoSurgeryStep(patient, part, doctor,
                    "SurgeryOpenIncision", "SurgeryStepOpenIncisionScalpel", out var error), Is.True, error.ToString());
            }
        });

        await server.WaitRunTicks(45);
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.HasComponent<IncisionOpenComponent>(firstPart), Is.True);
            Assert.That(entities.HasComponent<IncisionOpenComponent>(secondPart), Is.True);
            Assert.That(consciousness.TryGetNerveSystem(single, out var firstNerve), Is.True);
            Assert.That(consciousness.TryGetNerveSystem(doublePatient, out var secondNerve), Is.True);
            Assert.That(pain.TryGetPainModifier(firstNerve!.Value.Owner, firstPart, "SurgeryPain", out var firstPain), Is.True);
            Assert.That(pain.TryGetPainModifier(secondNerve!.Value.Owner, secondPart, "SurgeryPain", out var secondPain), Is.True);
            Assert.That(secondPain!.Value.Change, Is.EqualTo(firstPain!.Value.Change),
                "A completed incision must not be repeated by a second surgeon's pending action.");
            var singleDamage = entities.GetComponent<Content.Shared.Damage.Components.DamageableComponent>(single).Damage;
            var doubleDamage = entities.GetComponent<Content.Shared.Damage.Components.DamageableComponent>(doublePatient).Damage;
            Assert.That(singleDamage.DamageDict.TryGetValue("Bloodloss", out var singleLoss), Is.True);
            Assert.That(doubleDamage.DamageDict.TryGetValue("Bloodloss", out var doubleLoss), Is.True);
            Assert.That(doubleLoss, Is.EqualTo(singleLoss), "A second incision must not apply duplicate blood loss.");
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task DetachedLimbCancelsPendingIncision()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var hands = entities.System<SharedHandsSystem>();
        var map = await pair.CreateTestMap();
        EntityUid patient = default, part = default;
        await server.WaitAssertion(() =>
        {
            patient = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var doctor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            foreach (var actor in new[] { patient, doctor })
            {
                entities.EnsureComponent<BreathingImmunityComponent>(actor);
                entities.EnsureComponent<PressureImmunityComponent>(actor);
            }
            entities.System<StandingStateSystem>().Down(patient);
            part = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            Assert.That(hands.TryPickup(doctor, entities.SpawnAttachedTo("Scalpel", map.GridCoords)), Is.True);
            Assert.That(surgery.TryDoSurgeryStep(patient, part, doctor,
                "SurgeryOpenIncision", "SurgeryStepOpenIncisionScalpel", out var error), Is.True, error.ToString());
            entities.System<SharedTransformSystem>().AttachToGridOrMap(part);
            Assert.That(entities.GetComponent<BodyPartComponent>(part).Body, Is.Null);
        });
        await server.WaitRunTicks(120);
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.HasComponent<IncisionOpenComponent>(part), Is.False,
                "An action for the original patient must not continue on a detached body part.");
        });
        await pair.CleanReturnAsync();
    }
}
