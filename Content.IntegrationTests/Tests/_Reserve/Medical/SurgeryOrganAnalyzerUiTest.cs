using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Content.Client.HealthAnalyzer.UI;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server.Body.Systems;
using Content.Server.Medical;
using Content.Shared._Shitmed.Medical.HealthAnalyzer;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Systems;
using Content.Shared.Body.Organ;
using Content.Shared.Body.Part;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgeryOrganAnalyzerUiTest : InteractionTest
{
    protected override string PlayerPrototype => "MobHuman";

    [Test]
    public async Task OrganWindowShowsNewTransplantBeforeEntityReplicationAndRemovesDestroyedOrgan()
    {
        await SpawnTarget("MobHuman");
        var patient = STarget!.Value;
        var replacement = default(EntityUid);
        var replacementNet = default(NetEntity);
        HealthAnalyzerOrgansMessage message = null;
        const string prototypeId = "OrganGoliathHeart";
        await RunTicks(10);
        await Server.WaitAssertion(() =>
        {
            var body = SEntMan.System<BodySystem>();
            var trauma = SEntMan.System<TraumaSystem>();
            var chest = body.GetBodyChildrenOfType(patient, BodyPartType.Chest).Single().Id;
            var oldHeart = body.GetPartOrgans(chest).Single(organ => organ.Component.SlotId == "heart");
            var oldNet = SEntMan.GetNetEntity(oldHeart.Id);
            body.RemoveOrgan(oldHeart.Id, oldHeart.Component);
            replacement = SEntMan.SpawnAttachedTo(prototypeId, SEntMan.GetCoordinates(TargetCoords));
            replacementNet = SEntMan.GetNetEntity(replacement);
            var organ = SEntMan.GetComponent<OrganComponent>(replacement);
            Assert.That(trauma.TryCreateOrganDamageModifier(replacement, organ.IntegrityCap / 2, replacement, "AnalyzerTransplantTest"), Is.True);
            Assert.That(body.InsertOrgan(chest, replacement, "heart"), Is.True);
            message = Scan();
            Assert.That(message.Organs.ContainsKey(oldNet), Is.False);
            Assert.That(message.Organs.ContainsKey(replacementNet), Is.True);
        });

        await Client.WaitAssertion(() =>
        {
            Assert.That(CEntMan.TryGetEntity(replacementNet, out _), Is.False,
                "This check simulates an analyzer response arriving before the new contained organ.");
            AssertHeartRow(message!, true);
        });
        await RunTicks(20);
        await Client.WaitAssertion(() => AssertHeartRow(message!, true));

        await Server.WaitAssertion(() =>
        {
            var organ = SEntMan.GetComponent<OrganComponent>(replacement);
            Assert.That(SEntMan.System<TraumaSystem>().TryCreateOrganDamageModifier(replacement,
                organ.IntegrityCap + 10, replacement, "AnalyzerDestructionTest"), Is.True);
            message = Scan();
            Assert.That(message.Organs.ContainsKey(replacementNet), Is.False);
        });
        await RunTicks(5);
        await Client.WaitAssertion(() => AssertHeartRow(message!, false));

        HealthAnalyzerOrgansMessage Scan()
        {
            var analyzer = SEntMan.System<HealthAnalyzerSystem>();
            var fetch = typeof(HealthAnalyzerSystem).GetMethod("FetchOrganData", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var organs = (Dictionary<NetEntity, OrganTraumaData>) fetch.Invoke(analyzer, [patient])!;
            return new HealthAnalyzerOrgansMessage(SEntMan.GetNetEntity(patient), float.NaN, float.NaN, true, new(), 0, null, organs);
        }

        void AssertHeartRow(HealthAnalyzerOrgansMessage data, bool present)
        {
            using var window = new HealthAnalyzerWindow();
            window.Populate(data);
            var name = Client.ResolveDependency<IPrototypeManager>().Index<EntityPrototype>(prototypeId).Name;
            var groups = window.FindControl<BoxContainer>("GroupsContainer");
            var row = Labels(groups).SingleOrDefault(label => label.Text != null
                && label.Text.Contains(name, System.StringComparison.OrdinalIgnoreCase));
            if (present)
            {
                Assert.That(row, Is.Not.Null, "The analyzer must not omit an implanted organ while its entity is pending.");
                Assert.That(row!.Text, Does.Contain("50"));
            }
            else
                Assert.That(row, Is.Null, "The destroyed organ must no longer appear.");
        }

        static IEnumerable<Label> Labels(Control parent)
        {
            foreach (var child in parent.Children)
            {
                if (child is Label label)
                    yield return label;
                foreach (var nested in Labels(child))
                    yield return nested;
            }
        }
    }
}
