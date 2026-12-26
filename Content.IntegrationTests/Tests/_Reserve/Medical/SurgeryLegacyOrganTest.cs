using System.Linq;
using Content.Server._Shitmed.Medical.Surgery;
using Content.Server.Body.Systems;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._Shitmed.Medical.Surgery.Conditions;
using Content.Shared.Body.Organ;
using Content.Shared.Body.Part;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgeryLegacyOrganTest
{
    [TestPrototypes]
    private const string Prototypes = @"
- type: entity
  id: SurgeryLegacyHeart
  parent: OrganHumanHeart
  components:
  - type: Organ
    intCap: 120
    integrity: 100
";

    [Test]
    public async Task OrganWithRecordedIntegrityButNoModifierRemainsRepairable()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var surgery = entities.System<SurgerySystem>();
        var map = await pair.CreateTestMap();
        await server.WaitAssertion(() =>
        {
            var patient = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var doctor = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var chest = body.GetBodyChildrenOfType(patient, BodyPartType.Chest).Single().Id;
            var heart = body.GetPartOrgans(chest).Single(o => o.Component.SlotId == "heart");
            body.RemoveOrgan(heart.Id, heart.Component);
            var restored = entities.SpawnAttachedTo("SurgeryLegacyHeart", map.GridCoords);
            var organ = entities.GetComponent<OrganComponent>(restored);
            Assert.That((double) organ.OrganIntegrity, Is.EqualTo(100d));
            Assert.That(body.InsertOrgan(chest, restored, "heart"), Is.True);
            var operation = surgery.GetSingleton("SurgeryHealOrgans")!.Value;
            var step = surgery.GetSingleton("SurgeryStepHealOrgans")!.Value;
            var valid = new SurgeryValidEvent(patient, chest);
            entities.EventBus.RaiseLocalEvent(operation, ref valid);
            Assert.That(valid.Cancelled, Is.False);
            var ev = new SurgeryStepEvent(doctor, patient, chest, entities.SpawnAttachedTo("Hemostat", map.GridCoords), operation, step, false);
            entities.EventBus.RaiseLocalEvent(step, ref ev);
            Assert.That(organ.OrganIntegrity, Is.EqualTo(organ.IntegrityCap));
        });
        await pair.CleanReturnAsync();
    }
}
