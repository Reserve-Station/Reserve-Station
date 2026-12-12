using System.Linq;
using Content.Server.Body.Systems;
using Content.Shared._Reserve.Medical;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Components;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Components;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Systems;
using Content.Shared.Body.Part;
using Content.Shared.FixedPoint;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SelfSealingStumpTest
{
    [TestCase("MobSlimePerson", false, true)]
    [TestCase("MobSlimePerson", true, true)]
    [TestCase("MobHuman", false, false)]
    [TestCase("MobHuman", true, false)]
    public async Task LimbLossRespectsStumpTreatment(string prototype, bool destroyed, bool selfSealing)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var wounds = entities.System<WoundSystem>();
        var trauma = entities.System<TraumaSystem>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var mob = entities.SpawnEntity(prototype, map.GridCoords);
            var hand = body.GetBodyChildrenOfType(mob, BodyPartType.Hand)
                .First(part => part.Component.Symmetry == BodyPartSymmetry.Left);
            Assert.That(body.TryGetParentBodyPart(hand.Id, out var parent, out _), Is.True);
            var arm = parent!.Value;
            Assert.That(entities.HasComponent<SelfSealingStumpComponent>(arm), Is.EqualTo(selfSealing));

            // Оставляем обычную кровоточащую рану на сохранившейся конечности.
            Assert.That(wounds.TryInduceWound(arm, "Slash", 2f, out var cut), Is.True);
            var bleeding = entities.GetComponent<BleedInflicterComponent>(cut!.Value.Owner);
            var before = bleeding.BleedingAmountRaw;
            Assert.That(bleeding.IsBleeding, Is.True);
            Assert.That(before, Is.GreaterThan(FixedPoint2.Zero));

            var woundable = entities.GetComponent<WoundableComponent>(hand.Id);
            if (destroyed)
                wounds.DestroyWoundable(arm, hand.Id, woundable);
            else
                Assert.That(trauma.TryInflictTrauma((hand.Id, woundable), TraumaSystem.Dismemberment, 15f), Is.True);

            Assert.That(body.GetBodyPartCount(mob, BodyPartType.Hand), Is.EqualTo(1));
            Assert.That(trauma.HasWoundableTrauma(arm, TraumaSystem.Dismemberment), Is.EqualTo(!selfSealing));
            Assert.That(trauma.HasHealingBlockingTrauma(arm), Is.EqualTo(!selfSealing));

            if (selfSealing)
            {
                Assert.That(bleeding.IsBleeding, Is.True);
                Assert.That(bleeding.BleedingAmountRaw, Is.EqualTo(before));
                Assert.That(wounds.GetWoundableWounds(arm).Count(), Is.EqualTo(1));
                Assert.That(wounds.TryHealBleedingWounds(arm, -100f, out _), Is.True);
                Assert.That(bleeding.IsBleeding, Is.False);
            }
            else
            {
                Assert.That(wounds.GetWoundableWoundsWithComp<BleedInflicterComponent>(arm)
                    .Any(wound => wound.Comp2.BleedingAmountRaw >= 20), Is.True);
            }
        });

        await pair.CleanReturnAsync();
    }
}
