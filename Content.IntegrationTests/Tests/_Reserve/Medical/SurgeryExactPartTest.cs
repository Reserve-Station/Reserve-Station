using System.Linq;
using Content.Server._Shitmed.Medical.Surgery;
using Content.Server.Body.Systems;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Components;
using Content.Shared.Body.Part;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgeryExactPartTest
{
    [Test]
    public async Task ExtraArmsReceiveTreatmentOnlyOnTheSelectedLimb()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var damage = entities.System<DamageableSystem>();
        var map = await pair.CreateTestMap();
        await server.WaitAssertion(() =>
        {
            var doctor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var open = surgery.GetSingleton("SurgeryOpenIncision")!.Value;
            var tend = surgery.GetSingleton("SurgeryTendWoundsBrute")!.Value;
            var scalpel = entities.SpawnAttachedTo("Scalpel", map.GridCoords);
            var hemostat = entities.SpawnAttachedTo("Hemostat", map.GridCoords);
            for (var cycle = 0; cycle < 12; cycle++)
            {
                var patient = entities.SpawnAttachedTo("MobOrangeExperiment", map.GridCoords);
                var arms = body.GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Select(p => p.Id).ToArray();
                Assert.That(arms, Has.Length.EqualTo(2));
                var target = arms[cycle % 2];
                var other = arms[(cycle + 1) % 2];
                foreach (var arm in arms)
                {
                    var hit = new DamageSpecifier();
                    hit.DamageDict["Blunt"] = 4; // Keep this test below the trauma floor; severe wounds have separate tests.
                    damage.TryChangeDamage(arm, hit, ignoreResistances: true);
                }
                var targetComp = entities.GetComponent<WoundableComponent>(target);
                var otherComp = entities.GetComponent<WoundableComponent>(other);
                var oldTarget = targetComp.WoundableIntegrity;
                var oldOther = otherComp.WoundableIntegrity;
                var wounds = entities.System<Content.Shared._Shitmed.Medical.Surgery.Wounds.Systems.WoundSystem>();
                var before = new Content.Shared._Shitmed.Medical.Surgery.Conditions.SurgeryValidEvent(patient, target);
                entities.EventBus.RaiseLocalEvent(tend, ref before);
                Assert.That(before.Cancelled, Is.False, $"The selected wound is not surgically treatable in cycle {cycle}.");
                Step(open, "SurgeryStepOpenIncisionScalpel", scalpel);
                Step(tend, "SurgeryStepRepairBruteTissue", hemostat);
                if (targetComp.WoundableIntegrity == oldTarget)
                {
                    TestContext.Out.WriteLine($"Cycle {cycle}: target={targetComp.WoundableIntegrity}, other={otherComp.WoundableIntegrity}, body damage={entities.GetComponent<Content.Shared.Damage.Components.DamageableComponent>(patient).TotalDamage}, part damage={entities.GetComponent<Content.Shared.Damage.Components.DamageableComponent>(target).TotalDamage}");
                    foreach (var wound in wounds.GetWoundableWounds(target))
                        TestContext.Out.WriteLine($"Wound {wound.Comp.DamageType}: group={wound.Comp.DamageGroup}, severity={wound.Comp.WoundSeverityPoint}, scar={wound.Comp.IsScar}, healable={wounds.CanHealWound(wound)}");
                    var direct = new DamageSpecifier();
                    direct.DamageDict["Blunt"] = -15;
                    damage.TryChangeDamage(patient, direct, ignoreResistances: true, partMultiplier: 0.5f, exactPart: target);
                    TestContext.Out.WriteLine($"After explicit damage API: target={targetComp.WoundableIntegrity}, other={otherComp.WoundableIntegrity}");
                    Assert.Fail($"Surgery failed to treat the selected arm in cycle {cycle}.");
                }
                Assert.That(targetComp.WoundableIntegrity, Is.GreaterThan(oldTarget), $"Selected arm was not healed in cycle {cycle}.");
                Assert.That(otherComp.WoundableIntegrity, Is.EqualTo(oldOther), $"Unselected arm was healed in cycle {cycle}.");

                void Step(EntityUid operation, EntProtoId stepId, EntityUid tool)
                {
                    var step = surgery.GetSingleton(stepId)!.Value;
                    var ev = new SurgeryStepEvent(doctor, patient, target, tool, operation, step, false);
                    entities.EventBus.RaiseLocalEvent(step, ref ev);
                }
            }
        });
        await pair.CleanReturnAsync();
    }
}
