// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using System.Linq;
using Content.Client.ContextMenu.UI;
using Content.Client.UserInterface.Controls;
using Content.Server._Reserve.Holoparasites;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction.Events;
using Content.Shared.Mind;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Holoparasites;

[TestFixture]
public sealed class ReserveGuardianPresentationTest
{
    [TestCase("ru-RU", "Телепатия стража")]
    [TestCase("en-US", "Guardian's telepathy")]
    public async Task SelectorRendersLocalizedChoices(string culture, string telepathy)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true,
            Dirty = true,
            DummyTicker = false,
        });
        var server = pair.Server;
        var client = pair.Client;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var hands = server.System<SharedHandsSystem>();
        var minds = server.System<SharedMindSystem>();
        var loc = client.ResolveDependency<ILocalizationManager>();
        var ui = client.ResolveDependency<IUserInterfaceManager>();
        var ids = new[]
        {
            "MobHoloparasiteGuardianStandard",
            "MobHoloparasiteGuardianAssassin",
            "MobHoloparasiteGuardianCharger",
            "MobHoloparasiteGuardianLightning",
        };
        var actions = new[]
        {
            "ActionReserveHoloparasiteManifest",
            "ActionReserveHoloparasiteAssassin",
            "ActionReserveHoloparasiteCharger",
            "ActionTelepathyGuardian",
            "ActionReserveHoloparasitePermission",
        };
        await client.WaitAssertion(() =>
        {
            loc.SetCulture(CultureInfo.GetCultureInfo(culture));
            Assert.That(loc.GetString("ent-ActionTelepathyGuardian"), Is.EqualTo(telepathy));
            Assert.That(loc.GetString("telepathic-whisper-title"), Is.EqualTo(culture == "ru-RU" ? "Телепатический шёпот" : "Telepathic Whisper"));
            Assert.That(loc.GetString("telepathic-whisper-message"), Is.EqualTo(culture == "ru-RU" ? "Сообщение" : "Message"));
            Assert.That(loc.TryGetString("telepathic-whisper-flavor", out var flavor), Is.True);
            Assert.That(flavor, Is.Not.Empty);
            Assert.That(loc.TryGetString("telepathic-whisper-self", out var message, ("name", "Guard"), ("message", "Test")), Is.True);
            Assert.That(message, Does.Contain("Guard").And.Contain("Test"));
            foreach (var id in ids.Concat(actions))
            {
                Assert.That(loc.TryGetString("ent-" + id, out var name), Is.True, id);
                Assert.That(name, Is.Not.Empty);
                Assert.That(loc.TryGetString("ent-" + id + ".desc", out var description), Is.True, id);
                Assert.That(description, Is.Not.Empty);
            }
        });

        EntityUid host = default, injector = default;
        await server.WaitAssertion(() =>
        {
            host = entities.SpawnEntity("MobHuman", map.GridCoords);
            var mind = minds.CreateMind(pair.Player!.UserId, "Guardian presentation test");
            minds.TransferTo(mind.Owner, host);
            injector = entities.SpawnEntity("HoloparasiteInjector", map.GridCoords);
            Assert.That(hands.TryPickup(host, injector), Is.True);
            Assert.That(entities.GetComponent<GuardianClassSelectorComponent>(injector).Options.Count, Is.EqualTo(4));
            var use = new UseInHandEvent(host);
            entities.EventBus.RaiseLocalEvent(injector, use);
            Assert.That(use.Handled, Is.True);
        });
        await pair.RunTicksSync(30);
        await client.WaitAssertion(() =>
        {
            var menu = ui.WindowRoot.Children.OfType<RadialMenu>().Single();
            var container = menu.Children.OfType<RadialContainer>().Single();
            var choices = container.Children.OfType<RadialMenuButton>().ToArray();
            Assert.That(choices.Length, Is.EqualTo(4));
            var expected = ids.Select(id => loc.GetString("ent-" + id)).ToArray();
            Assert.That(choices.Select(button => button.ToolTip).ToArray(), Is.EqualTo(expected));
            var textures = choices.Select(button => button.Children.OfType<LayeredTextureRect>().Single().Textures.Single()).ToArray();
            Assert.That(textures.All(texture => texture != null), Is.True);
            Assert.That(textures.Distinct().Count(), Is.EqualTo(4));
            menu.Close();
        });
        await pair.RunTicksSync(10);
        await server.WaitAssertion(() =>
        {
            var selection = entities.GetComponent<GuardianClassSelectorComponent>(injector);
            Assert.That(selection.SelectingUser, Is.Null);
            Assert.That(selection.InjectionTarget, Is.Null);
            Assert.That(entities.GetComponent<Content.Server.Guardian.GuardianCreatorComponent>(injector).Used, Is.False);
            var use = new UseInHandEvent(host);
            entities.EventBus.RaiseLocalEvent(injector, use);
            Assert.That(use.Handled, Is.True);
        });
        await pair.RunTicksSync(15);
        await client.WaitAssertion(() =>
        {
            var menu = ui.WindowRoot.Children.OfType<RadialMenu>().Single();
            Assert.That(menu.Children.OfType<RadialContainer>().Single().Children.OfType<RadialMenuButton>().Count(), Is.EqualTo(4));
            menu.Close();
        });
        await pair.RunTicksSync(10);
        await server.WaitAssertion(() => Assert.That(entities.GetComponent<GuardianClassSelectorComponent>(injector).InjectionTarget, Is.Null));
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task DisappearingEntityWithOpenContextSubmenuDoesNotCrash()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        await pair.Client.WaitAssertion(() =>
        {
            var context = new ContextMenuUIController();
            var root = new ContextMenuPopup(context, null);
            var element = new ContextMenuElement("guardian") { ParentMenu = root };
            root.MenuBody.AddChild(element);
            var popup = new ContextMenuPopup(context, element);
            popup.MenuBody.AddChild(new Label { Text = "test verb" });
            var hideCount = 0;
            popup.OnPopupHide += () =>
            {
                hideCount++;
                popup.MenuBody.RemoveAllChildren();
            };
            context.Menus.Push(root);
            context.Menus.Push(popup);
            root.Open();
            popup.Open();
            // The same lifetime sequence as an entity leaving the context menu while its submenu is open.
            Assert.DoesNotThrow(element.Dispose);
            Assert.That(hideCount, Is.EqualTo(1));
            Assert.That(popup.Disposed, Is.True);
            Assert.That(context.Menus.Peek(), Is.EqualTo(root));
            root.Dispose();
        });
        await pair.CleanReturnAsync();
    }
}
