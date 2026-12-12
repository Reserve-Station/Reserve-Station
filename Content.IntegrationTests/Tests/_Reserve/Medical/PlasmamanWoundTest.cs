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
public sealed class PlasmamanWoundTest
{
    [TestCase("MobPlasmaman", false, false)]
    [TestCase("MobPlasmaman", true, false)]
    [TestCase("MobHuman", false, true)]
    [TestCase("MobHuman", true, true)]
    public async Task WoundsAndAmputationRespectBloodlessness(string prototype, bool destroyed, bool canBleed)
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
            foreach (var part in body.GetBodyChildren(mob))
            {
                Assert.That(entities.GetComponent<WoundableComponent>(part.Id).CanBleed, Is.EqualTo(canBleed));
                Assert.That(entities.HasComponent<SelfSealingStumpComponent>(part.Id), Is.EqualTo(!canBleed));
            }

            var hand = body.GetBodyChildrenOfType(mob, BodyPartType.Hand)
                .First(part => part.Component.Symmetry == BodyPartSymmetry.Left);
            Assert.That(body.TryGetParentBodyPart(hand.Id, out var parent, out _), Is.True);
            var arm = parent!.Value;

            // Проверяем новую рану и её повторное повреждение.
            Assert.That(wounds.TryInduceWound(arm, "Slash", 2f, out var cut), Is.True);
            Assert.That(wounds.TryInduceWound(arm, "Slash", 2f, out var continued), Is.True);
            Assert.That(continued!.Value.Owner, Is.EqualTo(cut!.Value.Owner));
            var bleeding = entities.GetComponent<BleedInflicterComponent>(cut.Value.Owner);
            Assert.That(bleeding.IsBleeding, Is.EqualTo(canBleed));
            Assert.That(bleeding.BleedingAmountRaw > FixedPoint2.Zero, Is.EqualTo(canBleed));
            Assert.That(wounds.CanHealWound(cut.Value.Owner), Is.EqualTo(!canBleed));

            var woundable = entities.GetComponent<WoundableComponent>(hand.Id);
            if (destroyed)
                wounds.DestroyWoundable(arm, hand.Id, woundable);
            else
                Assert.That(trauma.TryInflictTrauma((hand.Id, woundable), TraumaSystem.Dismemberment, 15f), Is.True);

            Assert.That(body.GetBodyPartCount(mob, BodyPartType.Hand), Is.EqualTo(1));
            Assert.That(trauma.HasWoundableTrauma(arm, TraumaSystem.Dismemberment), Is.EqualTo(canBleed));
            Assert.That(trauma.HasHealingBlockingTrauma(arm), Is.EqualTo(canBleed));

            if (!canBleed)
            {
                Assert.That(wounds.GetWoundableWounds(arm).Count(), Is.EqualTo(1));
                Assert.That(wounds.GetWoundableWoundsWithComp<BleedInflicterComponent>(arm)
                    .Any(wound => wound.Comp2.IsBleeding || wound.Comp2.BleedingAmountRaw > FixedPoint2.Zero), Is.False);
                var before = wounds.GetWoundableSeverityPoint(arm);
                Assert.That(wounds.TryHealWoundsOnWoundable(arm, 1f, out var healed), Is.True);
                Assert.That(healed, Is.GreaterThan(FixedPoint2.Zero));
                Assert.That(wounds.GetWoundableSeverityPoint(arm), Is.LessThan(before));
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
