using System.Collections.Generic;
using Content.Server.Atmos.Components;
using Content.Shared._Shitmed.Body.Components;
using Content.Shared.Damage.Components;
using Content.Client._Shitmed.Targeting;
using Content.Client._Shitmed.UserInterface.Systems.PartStatus.Widgets;
using Content.IntegrationTests.Tests.Interaction;
using Content.Shared._Shitmed.Medical.Surgery.Wounds;
using Content.Shared._Shitmed.Targeting;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.GameObjects;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgeryBodyStatusUiTest : InteractionTest
{
    protected override string PlayerPrototype => "MobSynth";

    [Test]
    public async Task BodyDollRefreshesFromAuthoritativeComponentState()
    {
        await Server.WaitAssertion(() =>
        {
            SEntMan.EnsureComponent<BreathingImmunityComponent>(SPlayer);
            SEntMan.EnsureComponent<PressureImmunityComponent>(SPlayer);
            SEntMan.EnsureComponent<GodmodeComponent>(SPlayer);
        });
        var lastStatus = WoundableSeverity.Healthy;
        await Client.WaitAssertion(() =>
        {
            var system = CEntMan.System<TargetingSystem>();
            system.PartStatusUpdate += OnUpdate;
        });
        try
        {
            await SetStatus(WoundableSeverity.Minor);
            await Client.WaitAssertion(() => AssertStatus(WoundableSeverity.Minor));
            await SetStatus(WoundableSeverity.Healthy);
            await Client.WaitAssertion(() => AssertStatus(WoundableSeverity.Healthy));
        }
        finally
        {
            await Client.WaitPost(() => CEntMan.System<TargetingSystem>().PartStatusUpdate -= OnUpdate);
        }

        void OnUpdate(TargetingComponent component)
        {
            lastStatus = component.BodyStatus[TargetBodyPart.LeftArm];
        }

        async Task SetStatus(WoundableSeverity severity)
        {
            await Server.WaitPost(() =>
            {
                var component = SEntMan.GetComponent<TargetingComponent>(SPlayer);
                component.BodyStatus = new Dictionary<TargetBodyPart, WoundableSeverity>(component.BodyStatus)
                {
                    [TargetBodyPart.LeftArm] = severity,
                };
                SEntMan.Dirty(SPlayer, component);
            });
            await RunTicks(30);
            await Server.WaitAssertion(() => Assert.That(SEntMan.GetComponent<TargetingComponent>(SPlayer).BodyStatus[TargetBodyPart.LeftArm], Is.EqualTo(severity), "Server state must remain stable in the isolated test."));
        }

        void AssertStatus(WoundableSeverity severity)
        {
            Assert.That(CEntMan.GetComponent<TargetingComponent>(CPlayer).BodyStatus[TargetBodyPart.LeftArm], Is.EqualTo(severity));
            Assert.That(lastStatus, Is.EqualTo(severity), "The UI must refresh after the replicated state, even without an extra event.");
            var widget = UiMan.GetActiveUIWidgetOrNull<PartStatusControl>();
            if (widget == null)
                return; // Headless clients can omit the HUD; the UI callback above is still exercised.
            var icon = widget.FindControl<TextureRect>("DollLeftArm");
            var spec = new SpriteSpecifier.Rsi(new ResPath("/Textures/_Shitmed/Interface/Targeting/Status/leftarm.rsi"), $"leftarm_{(int) severity}");
            Assert.That(icon.Texture, Is.SameAs(CEntMan.System<SpriteSystem>().Frame0(spec)));
        }
    }
}
