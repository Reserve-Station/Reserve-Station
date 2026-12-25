// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server._Reserve.Holoparasites;
using Content.Server.Guardian;
using Content.Shared.Actions;
using Content.Shared.Actions.Components;
using Content.Shared.Mind;
using Robust.Client.Player;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using ClientActions = Content.Client.Actions.ActionsSystem;

namespace Content.IntegrationTests.Tests._Reserve.Holoparasites;

[TestFixture]
public sealed class ReserveGuardianClientActionTest
{
    [TestCase("MobHoloparasiteGuardianStandard", null)]
    [TestCase("MobHoloparasiteGuardianAssassin", "ActionReserveHoloparasiteAssassin")]
    [TestCase("MobHoloparasiteGuardianCharger", "ActionReserveHoloparasiteCharger")]
    [TestCase("MobHoloparasiteGuardianLightning", null)]
    public async Task ClientCanUseGuardianAndHostActions(string prototype, string special)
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
        var ents = server.EntMan;
        var containers = server.System<SharedContainerSystem>();
        var minds = server.System<SharedMindSystem>();
        var clientActions = client.System<ClientActions>();
        var player = client.ResolveDependency<IPlayerManager>();
        EntityUid host = default;
        EntityUid spirit = default;
        EntityUid mind = default;

        await server.WaitAssertion(() =>
        {
            host = ents.SpawnEntity("MobHuman", map.GridCoords);
            spirit = ents.SpawnEntity(prototype, map.GridCoords);
            var bond = ents.AddComponent<GuardianHostComponent>(host);
            bond.HostedGuardian = spirit;
            ents.GetComponent<GuardianComponent>(spirit).Host = host;
            Assert.That(containers.Insert(spirit, bond.GuardianContainer), Is.True);
            ents.EventBus.RaiseLocalEvent(spirit, new GuardianLinkedToHostEvent(host), true);
            mind = minds.CreateMind(pair.Player!.UserId, "Guardian network test").Owner;
            minds.TransferTo(mind, spirit);
        });
        await pair.RunTicksSync(30);

        Entity<ActionComponent> FindAction(string id)
        {
            Assert.That(player.LocalEntity, Is.Not.Null);
            return clientActions.GetActions(player.LocalEntity!.Value)
                .Single(action => client.EntMan.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID == id);
        }

        await client.WaitAssertion(() =>
        {
            var manifest = FindAction("ActionReserveHoloparasiteManifest");
            Assert.That(manifest.Comp.Enabled, Is.True);
            Assert.That(manifest.Comp.Icon, Is.Not.Null);
            Assert.That(manifest.Comp.CheckCanInteract, Is.False);
            Assert.That(manifest.Comp.CheckConsciousness, Is.False);
            var telepathy = FindAction("ActionTelepathyGuardian");
            Assert.That(telepathy.Comp.Icon, Is.Not.Null);
            Assert.That(client.EntMan.GetComponent<TargetActionComponent>(telepathy.Owner).Range, Is.EqualTo(15f));
            var actions = clientActions.GetActions(player.LocalEntity!.Value)
                .Select(action => client.EntMan.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID).ToArray();
            Assert.That(actions, Does.Not.Contain("ActionSelfToggleGuardian"));
            Assert.That(actions.Count(a => a == "ActionReserveHoloparasiteAssassin"), Is.EqualTo(special == "ActionReserveHoloparasiteAssassin" ? 1 : 0));
            Assert.That(actions.Count(a => a == "ActionReserveHoloparasiteCharger"), Is.EqualTo(special == "ActionReserveHoloparasiteCharger" ? 1 : 0));
            if (special != null)
            {
                var ability = FindAction(special);
                Assert.That(ability.Comp.Enabled, Is.True);
                Assert.That(ability.Comp.Icon, Is.Not.Null);
                Assert.That(ability.Comp.CheckCanInteract, Is.False);
                Assert.That(ability.Comp.CheckConsciousness, Is.False);
                clientActions.TriggerAction(ability);
            }
        });
        await pair.RunTicksSync(10);

        await server.WaitAssertion(() =>
        {
            var link = ents.GetComponent<GuardianComponent>(spirit);
            Assert.That(link.GuardianLoose, Is.False);
            if (ents.TryGetComponent<GuardianPhaseComponent>(spirit, out var phase))
                Assert.That(phase.Deadline, Is.Not.Null);
            if (ents.TryGetComponent<GuardianChargedStrikeComponent>(spirit, out var charge))
                Assert.That(charge.Charged, Is.True);
        });

        await client.WaitAssertion(() => clientActions.TriggerAction(FindAction("ActionReserveHoloparasiteManifest")));
        await pair.RunTicksSync(15);
        await server.WaitAssertion(() => Assert.That(ents.GetComponent<GuardianComponent>(spirit).GuardianLoose, Is.True));

        // The real action request validates cooldown before allowing recall.
        await client.WaitAssertion(() => clientActions.TriggerAction(FindAction("ActionReserveHoloparasiteManifest")));
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() => Assert.That(ents.GetComponent<GuardianComponent>(spirit).GuardianLoose, Is.True));
        await pair.RunTicksSync(130);
        await client.WaitAssertion(() => clientActions.TriggerAction(FindAction("ActionReserveHoloparasiteManifest")));
        await pair.RunTicksSync(15);
        await server.WaitAssertion(() =>
        {
            Assert.That(ents.GetComponent<GuardianComponent>(spirit).GuardianLoose, Is.False);
            Assert.That(ents.GetComponent<GuardianHostComponent>(host).GuardianContainer.Contains(spirit), Is.True);
            if (ents.TryGetComponent<GuardianPhaseComponent>(spirit, out var phase))
                Assert.That(phase.Deadline, Is.Null);
            minds.TransferTo(mind, host);
        });
        await pair.RunTicksSync(30);
        await client.WaitAssertion(() =>
        {
            var own = FindAction("ActionToggleGuardian");
            Assert.That(own.Comp.Icon, Is.Not.Null);
            Assert.That(clientActions.GetActions(player.LocalEntity!.Value)
                .Select(action => client.EntMan.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID),
                Does.Not.Contain("ActionReserveHoloparasiteManifest"));
            var permission = FindAction("ActionReserveHoloparasitePermission");
            Assert.That(permission.Comp.Icon, Is.Not.Null);
            Assert.That(permission.Comp.IconOn, Is.Not.Null);
            Assert.That(permission.Comp.Icon, Is.Not.EqualTo(permission.Comp.IconOn));
            Assert.That(permission.Comp.Toggled, Is.False);
            clientActions.TriggerAction(permission);
        });
        await pair.RunTicksSync(15);
        await server.WaitAssertion(() => Assert.That(ents.GetComponent<ReserveGuardianComponent>(spirit).AllowSelfManifest, Is.False));
        await client.WaitAssertion(() =>
        {
            Assert.That(FindAction("ActionReserveHoloparasitePermission").Comp.Toggled, Is.True);
            clientActions.TriggerAction(FindAction("ActionToggleGuardian"));
        });
        await pair.RunTicksSync(15);
        await server.WaitAssertion(() =>
        {
            Assert.That(ents.GetComponent<GuardianComponent>(spirit).GuardianLoose, Is.True);
            minds.TransferTo(mind, spirit);
        });
        await pair.RunTicksSync(30);
        // Returning is still possible while independent manifestation is blocked.
        await client.WaitAssertion(() => clientActions.TriggerAction(FindAction("ActionReserveHoloparasiteManifest")));
        await pair.RunTicksSync(15);
        await server.WaitAssertion(() => Assert.That(ents.GetComponent<GuardianComponent>(spirit).GuardianLoose, Is.False));
        await pair.RunTicksSync(130);
        await client.WaitAssertion(() => clientActions.TriggerAction(FindAction("ActionReserveHoloparasiteManifest")));
        await pair.RunTicksSync(15);
        await server.WaitAssertion(() =>
        {
            Assert.That(ents.GetComponent<GuardianComponent>(spirit).GuardianLoose, Is.False);
            minds.TransferTo(mind, host);
        });
        await pair.RunTicksSync(30);
        await client.WaitAssertion(() => clientActions.TriggerAction(FindAction("ActionReserveHoloparasitePermission")));
        await pair.RunTicksSync(15);
        await server.WaitAssertion(() => Assert.That(ents.GetComponent<ReserveGuardianComponent>(spirit).AllowSelfManifest, Is.True));
        await client.WaitAssertion(() => Assert.That(FindAction("ActionReserveHoloparasitePermission").Comp.Toggled, Is.False));
        await server.WaitAssertion(() => minds.TransferTo(mind, spirit));
        await pair.RunTicksSync(130);
        await client.WaitAssertion(() => clientActions.TriggerAction(FindAction("ActionReserveHoloparasiteManifest")));
        await pair.RunTicksSync(15);
        await server.WaitAssertion(() => Assert.That(ents.GetComponent<GuardianComponent>(spirit).GuardianLoose, Is.True));
        await pair.CleanReturnAsync();
    }
}
