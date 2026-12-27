using System.Linq;
using System.Numerics;
using Content.Server._Shitmed.Medical.Surgery;
using Content.Server.Atmos.Components;
using Content.Server.Body.Systems;
using Content.Shared._Shitmed.Body.Components;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._Shitmed.Medical.Surgery.Steps.Parts;
using Content.Shared.Body.Part;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Standing;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgeryInterruptionTest
{
    [TestCase("replace scalpel", false)]
    [TestCase("patient far", false)]
    [TestCase("doctor far", false)]
    [TestCase("patient nearby", true)]
    public async Task SurgeryRequiresSameToolAndNearbyPatient(string movement, bool completes)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var hands = entities.System<SharedHandsSystem>();
        var transform = entities.System<SharedTransformSystem>();
        var map = await pair.CreateTestMap();
        EntityUid patient = default, doctor = default, part = default;
        await server.WaitAssertion(() =>
        {
            patient = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            doctor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            foreach (var actor in new[] { patient, doctor })
            {
                entities.EnsureComponent<BreathingImmunityComponent>(actor);
                entities.EnsureComponent<PressureImmunityComponent>(actor);
            }
            entities.System<StandingStateSystem>().Down(patient);
            part = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            var tool = entities.SpawnAttachedTo("Scalpel", map.GridCoords);
            Assert.That(hands.TryPickup(doctor, tool), Is.True);
            Assert.That(surgery.TryDoSurgeryStep(patient, part, doctor,
                "SurgeryOpenIncision", "SurgeryStepOpenIncisionScalpel", out var error), Is.True, error.ToString());
        });
        await server.WaitRunTicks(5);
        await server.WaitAssertion(() =>
        {
            if (movement == "replace scalpel")
            {
                Assert.That(hands.TryDrop(doctor, hands.GetActiveItemOrSelf(doctor)), Is.True);
                Assert.That(hands.TryPickup(doctor, entities.SpawnAttachedTo("Scalpel", map.GridCoords)), Is.True);
                return;
            }

            var actor = movement == "doctor far" ? doctor : patient;
            var distance = movement == "patient nearby" ? 0.2f : 8f;
            transform.SetCoordinates(actor, map.GridCoords.Offset(new Vector2(distance, 0)));
        });
        await server.WaitRunTicks(120);
        await server.WaitAssertion(() =>
            Assert.That(entities.HasComponent<IncisionOpenComponent>(part), Is.EqualTo(completes)));

        if (movement == "replace scalpel")
        {
            EntityUid otherArm = default;
            await server.WaitAssertion(() =>
            {
                var other = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
                entities.EnsureComponent<BreathingImmunityComponent>(other);
                entities.EnsureComponent<PressureImmunityComponent>(other);
                entities.System<StandingStateSystem>().Down(other);
                otherArm = body.GetBodyChildrenOfType(other, BodyPartType.Arm, symmetry: BodyPartSymmetry.Right).Single().Id;
                Assert.That(surgery.TryDoSurgeryStep(other, part, doctor,
                    "SurgeryOpenIncision", "SurgeryStepOpenIncisionScalpel", out _), Is.False);
                Assert.That(surgery.TryDoSurgeryStep(other, otherArm, doctor,
                    "SurgeryOpenIncision", "SurgeryStepOpenIncisionScalpel", out var error), Is.True, error.ToString());
            });
            await server.WaitRunTicks(120);
            await server.WaitAssertion(() =>
            {
                Assert.That(entities.HasComponent<IncisionOpenComponent>(part), Is.False);
                Assert.That(entities.HasComponent<IncisionOpenComponent>(otherArm), Is.True);
            });
        }

        await pair.CleanReturnAsync();
    }
}
