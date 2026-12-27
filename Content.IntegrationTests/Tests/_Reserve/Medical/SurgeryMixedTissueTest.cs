using System.Collections.Generic;
using System.Linq;
using Content.Server._Shitmed.Medical.Surgery;
using Content.Server.Body.Systems;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._Shitmed.Medical.Surgery.Conditions;
using Content.Shared._Shitmed.Medical.Surgery.Steps.Parts;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Components;
using Content.Shared.Body.Part;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Humanoid.Prototypes;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgeryMixedTissueTest
{
    [Test]
    public async Task SwitchingBetweenBruisesAndBurnsLeavesNoPhantomOperationsAcrossSpecies()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var damage = entities.System<DamageableSystem>();
        var map = await pair.CreateTestMap();
        await server.WaitAssertion(() =>
        {
            var doctor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var blunt = surgery.GetSingleton("SurgeryTendWoundsBrute")!.Value;
            var burn = surgery.GetSingleton("SurgeryTendWoundsBurn")!.Value;
            var open = surgery.GetSingleton("SurgeryOpenIncision")!.Value;
            var scalpel = entities.SpawnAttachedTo("Scalpel", map.GridCoords);
            var hemostat = entities.SpawnAttachedTo("Hemostat", map.GridCoords);
            var cautery = entities.SpawnAttachedTo("Cautery", map.GridCoords);
            var tested = new List<string>();
            foreach (var species in prototypes.EnumeratePrototypes<SpeciesPrototype>())
            {
                var patient = entities.SpawnAttachedTo(species.Prototype, map.GridCoords);
                if (!entities.HasComponent<SurgeryTargetComponent>(patient))
                    continue;
                var part = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).FirstOrDefault().Id;
                if (!entities.TryGetComponent<WoundableComponent>(part, out var woundable) || !woundable.AllowWounds)
                    continue;
                for (var cycle = 0; cycle < 2; cycle++)
                {
                    var injury = new DamageSpecifier();
                    injury.DamageDict["Blunt"] = 6 + cycle;
                    injury.DamageDict["Heat"] = 7 + cycle;
                    damage.TryChangeDamage(part, injury, ignoreResistances: true);
                    Assert.That(Valid(blunt), Is.True, $"{species.ID}: bruises are not offered");
                    Assert.That(Valid(burn), Is.True, $"{species.ID}: burns are not offered");
                    Step(open, "SurgeryStepOpenIncisionScalpel", scalpel);
                    var first = cycle == 0 ? blunt : burn;
                    var second = cycle == 0 ? burn : blunt;
                    Repair(first, cycle == 0 ? "SurgeryStepRepairBruteTissue" : "SurgeryStepRepairBurnTissue");
                    Assert.That(Valid(second), Is.True, $"{species.ID}: one treatment must not erase the other injury");
                    Repair(second, cycle == 0 ? "SurgeryStepRepairBurnTissue" : "SurgeryStepRepairBruteTissue");
                    Assert.That(Valid(first), Is.False, $"{species.ID}: previous healed operation remains visible");
                    Assert.That(Valid(second), Is.True, $"{species.ID}: sealing the active operation is still required");
                    Step(second, "SurgeryStepSealTendWound", cautery);
                    Assert.That(entities.HasComponent<IncisionOpenComponent>(part), Is.False);
                    Assert.That(Valid(blunt), Is.False, $"{species.ID}: phantom bruise surgery");
                    Assert.That(Valid(burn), Is.False, $"{species.ID}: phantom burn surgery");
                    Assert.That(woundable.WoundableIntegrity, Is.EqualTo(woundable.IntegrityCap), species.ID);
                }
                tested.Add(species.ID);

                bool Valid(EntityUid operation)
                {
                    var ev = new SurgeryValidEvent(patient, part);
                    entities.EventBus.RaiseLocalEvent(operation, ref ev);
                    return !ev.Cancelled;
                }

                void Repair(EntityUid operation, EntProtoId stepId)
                {
                    for (var i = 0; i < 10; i++)
                    {
                        if (surgery.GetNextStep(patient, part, operation, doctor)?.Step == 2)
                            return;
                        Step(operation, stepId, hemostat);
                    }
                    Assert.Fail($"{species.ID}/{stepId}: repeatable treatment never completed");
                }

                void Step(EntityUid operation, EntProtoId stepId, EntityUid tool)
                {
                    var step = surgery.GetSingleton(stepId)!.Value;
                    var ev = new SurgeryStepEvent(doctor, patient, part, tool, operation, step, false);
                    entities.EventBus.RaiseLocalEvent(step, ref ev);
                }
            }
            TestContext.Out.WriteLine($"Mixed tissue cycles: {tested.Count * 2}; species ({tested.Count}): {string.Join(", ", tested)}");
            Assert.That(tested.Count, Is.GreaterThanOrEqualTo(30));
        });
        await pair.CleanReturnAsync();
    }
}
