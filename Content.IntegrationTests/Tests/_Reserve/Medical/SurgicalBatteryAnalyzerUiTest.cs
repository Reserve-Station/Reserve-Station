using System.Collections.Generic;
using System.Linq;
using Content.Client.HealthAnalyzer.UI;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server.Medical;
using Content.Server.Power.EntitySystems;
using Content.Shared._Shitmed.Medical.HealthAnalyzer;
using Content.Shared.PowerCell;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgicalBatteryAnalyzerUiTest : InteractionTest
{
    protected override string PlayerPrototype => "MobHuman";

    [TestCase("MobIPC")]
    [TestCase("MobSynth")]
    public async Task OrganWindowShowsBatteryConditionInsteadOfCharge(string species)
    {
        await SpawnTarget(species);
        var patient = STarget!.Value;
        HealthAnalyzerOrgansMessage message = null;
        string prototypeId = string.Empty;

        await Server.WaitAssertion(() =>
        {
            var power = SEntMan.System<PowerCellSystem>();
            Assert.That(power.TryGetBatteryFromSlot(patient, out var cell), Is.True);
            prototypeId = SEntMan.GetComponent<MetaDataComponent>(cell!.Value.Owner).EntityPrototype!.ID;
            SEntMan.System<BatterySystem>().SetCharge(cell.Value.Owner, cell.Value.Comp.MaxCharge / 4f);
            var scan = SEntMan.System<HealthAnalyzerSystem>().FetchSurgicalBatteryData(patient);
            Assert.That(scan, Is.Not.Null);
            message = new HealthAnalyzerOrgansMessage(SEntMan.GetNetEntity(patient), float.NaN, float.NaN,
                true, new(), 0, null, new(), scan);
        });

        await RunTicks(20);
        await Client.WaitAssertion(() =>
        {
            using var window = new HealthAnalyzerWindow();
            window.Populate(message!);
            var groups = window.FindControl<BoxContainer>("GroupsContainer");
            var name = Client.ResolveDependency<IPrototypeManager>().Index<EntityPrototype>(prototypeId).Name;
            var row = Labels(groups).Single(label => label.Text != null
                && label.Text.Contains(name, System.StringComparison.OrdinalIgnoreCase));
            Assert.That(row.Text, Does.Contain("100"));
            Assert.That(row.Text, Does.Not.Contain("25"));
        });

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