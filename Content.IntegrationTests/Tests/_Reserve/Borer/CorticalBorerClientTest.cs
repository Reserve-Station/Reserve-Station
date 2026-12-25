// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Client.HealthAnalyzer.UI;
using Content.Goobstation.Client._Reserve.CorticalBorer;
using Content.Goobstation.Server._Reserve.CorticalBorer;
using Content.Goobstation.Shared._Reserve.CorticalBorer;
using Content.Goobstation.Shared._Reserve.CorticalBorer.Components;
using Content.Shared.Mind;
using Content.Shared.MedicalScanner;
using Content.Shared._Shitmed.Medical.HealthAnalyzer;
using Robust.Client.Player;
using Robust.Client.UserInterface;
using Robust.Server.GameObjects;
using Robust.Shared.GameObjects;
using ClientActions = Content.Client.Actions.ActionsSystem;

namespace Content.IntegrationTests.Tests._Reserve.Borer;

[TestFixture]
public sealed class CorticalBorerClientTest
{
    [Test]
    public async Task ClientOpensBothGoobInterfacesAndBloodMode()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, DummyTicker = false,
        });
        var server = pair.Server;
        var client = pair.Client;
        var map = await pair.CreateTestMap();
        var ents = server.EntMan;
        var minds = server.System<SharedMindSystem>();
        var borerSystem = server.System<Content.Goobstation.Server._Reserve.CorticalBorer.CorticalBorerSystem>();
        var ui = server.System<UserInterfaceSystem>();
        var player = client.ResolveDependency<IPlayerManager>();
        var clientUi = client.ResolveDependency<IUserInterfaceManager>();
        var clientActions = client.System<ClientActions>();
        EntityUid worm = default, host = default;
        await server.WaitAssertion(() =>
        {
            worm = ents.SpawnEntity("MobCorticalBorer", map.GridCoords);
            host = ents.SpawnEntity("MobHuman", map.GridCoords);
            var mind = minds.CreateMind(pair.Player!.UserId, "Borer QA");
            minds.TransferTo(mind.Owner, worm);
            var borer = new Entity<CorticalBorerComponent>(worm, ents.GetComponent<CorticalBorerComponent>(worm));
            borerSystem.InfestTarget(borer, host);
            borerSystem.UpdateChems(borer, 250);
        });
        await pair.RunTicksSync(30);
        await client.WaitAssertion(() =>
        {
            var action = clientActions.GetActions(player.LocalEntity!.Value).Single(a =>
                client.EntMan.GetComponent<MetaDataComponent>(a.Owner).EntityPrototype?.ID == "ActionCorticalBorerChemMenu");
            clientActions.TriggerAction(action);
        });
        await pair.RunTicksSync(30);
        await client.WaitAssertion(() =>
        {
            var window = clientUi.WindowRoot.Children.OfType<CorticalBorerDispenserWindow>().Single();
            Assert.That(window.ReagentList.Children.OfType<CorticalBorerReagentCardControl>().Count(), Is.GreaterThanOrEqualTo(20));
            Assert.That(window.AmountGrid.Selected, Is.EqualTo("10"));
            window.AmountGrid.OnButtonPressed?.Invoke("5");
        });
        await pair.RunTicksSync(20);
        await server.WaitAssertion(() =>
        {
            Assert.That(ents.GetComponent<CorticalBorerComponent>(worm).InjectAmount, Is.EqualTo(5));
        });
        await client.WaitAssertion(() =>
        {
            var action = clientActions.GetActions(player.LocalEntity!.Value).Single(a =>
                client.EntMan.GetComponent<MetaDataComponent>(a.Owner).EntityPrototype?.ID == "ActionCheckBlood");
            clientActions.TriggerAction(action);
        });
        await pair.RunTicksSync(30);
        await client.WaitAssertion(() => Assert.That(clientUi.WindowRoot.Children.OfType<HealthAnalyzerWindow>().Count(), Is.EqualTo(1)));
        await server.WaitAssertion(() =>
        {
            Assert.That(ui.IsUiOpen(worm, HealthAnalyzerUiKey.Key, worm), Is.True);
            ui.RaiseUiMessage(worm, HealthAnalyzerUiKey.Key,
                new HealthAnalyzerModeSelectedMessage(ents.GetNetEntity(host), HealthAnalyzerMode.Chemicals) { Actor = worm });
        });
        await pair.RunTicksSync(35);
        await client.WaitAssertion(() => Assert.That(clientUi.WindowRoot.Children.OfType<HealthAnalyzerWindow>().Count(), Is.EqualTo(1)));
        await server.WaitAssertion(() =>
        {
            Assert.That(borerSystem.TryEjectBorer((worm, ents.GetComponent<CorticalBorerComponent>(worm))), Is.True);
        });
        await pair.RunTicksSync(15);
        await client.WaitAssertion(() =>
        {
            Assert.That(clientUi.WindowRoot.Children.OfType<CorticalBorerDispenserWindow>(), Is.Empty);
            Assert.That(clientUi.WindowRoot.Children.OfType<HealthAnalyzerWindow>(), Is.Empty);
        });
        await pair.CleanReturnAsync();
    }
}
