using System.Linq;
using Content.Server._Shitmed.Medical.Surgery;
using Content.Server.Body.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Conditions;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared.Body.Components;
using System.Collections.Generic;
using Content.Shared._Shitmed.Medical.Surgery.Steps.Parts;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Components;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Components;
using Content.Shared.Body.Organ;
using Content.Shared.Humanoid.Prototypes;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgerySpeciesAvailabilityTest
{
    [Test]
    public async Task OnlyActualDamageOffersHealingAcrossEverySpecies()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var trauma = entities.System<TraumaSystem>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var brute = surgery.GetSingleton("SurgeryTendWoundsBrute")!.Value;
            var burn = surgery.GetSingleton("SurgeryTendWoundsBurn")!.Value;
            var bones = surgery.GetSingleton("SurgeryMendBones")!.Value;
            var organs = surgery.GetSingleton("SurgeryHealOrgans")!.Value;

            var species = prototypes.EnumeratePrototypes<SpeciesPrototype>().OrderBy(s => s.ID).ToArray();
            Assert.That(species.Length, Is.GreaterThanOrEqualTo(10));
            var partCount = 0;
            var boneCount = 0;
            var organCount = 0;
            var testedSpecies = new List<string>();
            var nonSurgicalSpecies = new List<string>();

            foreach (var race in species)
            {
                var patient = entities.SpawnAttachedTo(race.Prototype, map.GridCoords);
                if (!entities.HasComponent<BodyComponent>(patient) || !entities.HasComponent<SurgeryTargetComponent>(patient))
                {
                    nonSurgicalSpecies.Add(race.ID);
                    continue;
                }

                testedSpecies.Add(race.ID);
                var parts = body.GetBodyChildren(patient).Select(p => p.Id).ToArray();
                Assert.That(parts, Is.Not.Empty, race.ID);
                foreach (var part in parts)
                {
                    partCount++;
                    var label = $"{race.ID}/{entities.GetComponent<MetaDataComponent>(part).EntityPrototype?.ID}";
                    foreach (var operation in new[] { brute, burn, bones, organs })
                        Assert.That(Valid(operation, patient, part), Is.False, $"Healthy {label}, before incision.");

                    entities.EnsureComponent<IncisionOpenComponent>(part);
                    foreach (var operation in new[] { brute, burn, bones, organs })
                        Assert.That(Valid(operation, patient, part), Is.False, $"Healthy {label}, after incision.");

                    if (entities.TryGetComponent<WoundableComponent>(part, out var woundable))
                    {
                        foreach (var bone in woundable.Bone.ContainedEntities)
                        {
                            if (!entities.TryGetComponent<BoneComponent>(bone, out var boneComp) || boneComp.IntegrityCap <= 10)
                                continue;

                            boneCount++;
                            Assert.That(trauma.SetBoneIntegrity(bone, boneComp.IntegrityCap - 10), Is.True, label);
                            Assert.That(Valid(bones, patient, part), Is.True, $"Damaged bone: {label}");
                            Assert.That(trauma.SetBoneIntegrity(bone, boneComp.IntegrityCap), Is.True, label);
                            Assert.That(Valid(bones, patient, part), Is.False, $"Repaired bone: {label}");
                        }
                    }

                    foreach (var organ in body.GetPartOrgans(part))
                    {
                        if (organ.Component.IntegrityCap <= 10)
                            continue;

                        if (!trauma.TryCreateOrganDamageModifier(organ.Id, 10, organ.Id, "SurgeryAvailabilityTest"))
                            continue;

                        organCount++;
                        Assert.That(Valid(organs, patient, part), Is.True, $"Damaged organ: {label}");
                        Assert.That(trauma.TryRemoveOrganDamageModifier(organ.Id, organ.Id, "SurgeryAvailabilityTest", organ.Component), Is.True);
                        Assert.That(Valid(organs, patient, part), Is.False, $"Repaired organ: {label}");
                    }
                }
            }

            TestContext.Out.WriteLine($"Surgical species ({testedSpecies.Count}): {string.Join(", ", testedSpecies)}; parts={partCount}; bones={boneCount}; organs={organCount}");
            TestContext.Out.WriteLine($"Non-surgical species: {string.Join(", ", nonSurgicalSpecies)}");
            Assert.That(testedSpecies.Count, Is.GreaterThanOrEqualTo(20));
            Assert.That(boneCount, Is.GreaterThan(0));
            Assert.That(organCount, Is.GreaterThan(0));

            bool Valid(EntityUid operation, EntityUid patient, EntityUid part)
            {
                var ev = new SurgeryValidEvent(patient, part);
                entities.EventBus.RaiseLocalEvent(operation, ref ev);
                return !ev.Cancelled;
            }
        });

        await pair.CleanReturnAsync();
    }
}