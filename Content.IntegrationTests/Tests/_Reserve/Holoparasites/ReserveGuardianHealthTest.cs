// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Client.Overlays;
using Content.Client.StatusIcon;
using Content.Server._Reserve.Holoparasites;
using Content.Server.Guardian;
using Content.Server.Medical.Components;
using Content.Shared._Goobstation.Wizard.Guardian;
using Content.Shared.Damage.Components;
using Content.Shared.Mind;
using Content.Shared.Polymorph;
using Content.Shared.StatusIcon;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using ClientActions = Content.Client.Actions.ActionsSystem;

namespace Content.IntegrationTests.Tests._Reserve.Holoparasites;

[TestFixture]
public sealed class ReserveGuardianHealthTest
{
    [TestCase("MobHoloparasiteGuardianStandard")]
    [TestCase("MobHoloparasiteGuardianAssassin")]
    [TestCase("MobHoloparasiteGuardianCharger")]
    [TestCase("MobHoloparasiteGuardianLightning")]
    public async Task MedicalHudShowsOnlyLinkedHost(string prototype)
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
        var player = client.ResolveDependency<IPlayerManager>();
        var overlays = client.ResolveDependency<IOverlayManager>();
        var icons = client.System<StatusIconSystem>();
        var clientActions = client.System<ClientActions>();
        EntityUid host = default, guardian = default, other = default, mind = default;
        NetEntity hostNet = default, otherNet = default;

        await server.WaitAssertion(() =>
        {
            host = ents.SpawnEntity("MobHuman", map.GridCoords);
            other = ents.SpawnEntity("MobDwarf", map.GridCoords);
            hostNet = ents.GetNetEntity(host);
            otherNet = ents.GetNetEntity(other);
            guardian = ents.SpawnEntity(prototype, map.GridCoords);
            var bond = ents.AddComponent<GuardianHostComponent>(host);
            bond.HostedGuardian = guardian;
            ents.GetComponent<GuardianComponent>(guardian).Host = host;
            var shared = ents.EnsureComponent<GuardianSharedComponent>(guardian);
            shared.Host = host;
            ents.Dirty(guardian, shared);
            Assert.That(containers.Insert(guardian, bond.GuardianContainer), Is.True);
            ents.EventBus.RaiseLocalEvent(guardian, new GuardianLinkedToHostEvent(host), true);
            mind = minds.CreateMind(pair.Player!.UserId, "Guardian host HUD test").Owner;
            minds.TransferTo(mind, guardian);
            Assert.That(ents.HasComponent<HealthAnalyzerComponent>(guardian), Is.False);
        });
        await pair.RunTicksSync(30);

        void CheckHud(NetEntity expected, NetEntity excluded)
        {
            var target = client.EntMan.GetEntity(expected);
            var unrelated = client.EntMan.GetEntity(excluded);
            var overlay = overlays.GetOverlay<EntityHealthBarOverlay>();
            Assert.That(overlay.GuardianHostOnly, Is.True);
            Assert.That(overlay.DamageContainers, Is.Empty);
            Assert.That(overlay.ShouldShow(target, client.EntMan.GetComponent<DamageableComponent>(target)), Is.True);
            Assert.That(overlay.ShouldShow(unrelated, client.EntMan.GetComponent<DamageableComponent>(unrelated)), Is.False);
            Assert.That(icons.GetStatusIcons(target).OfType<HealthIconPrototype>(), Is.Not.Empty);
            Assert.That(icons.GetStatusIcons(unrelated).OfType<HealthIconPrototype>(), Is.Empty);
            Assert.That(clientActions.GetActions(player.LocalEntity!.Value)
                .Select(action => client.EntMan.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID),
                Does.Not.Contain("ActionReserveHoloparasiteHealth"));
        }

        await client.WaitAssertion(() => CheckHud(hostNet, otherNet));
        await server.WaitAssertion(() => server.System<GuardianSystem>()
            .ToggleGuardian(host, ents.GetComponent<GuardianHostComponent>(host)));
        await pair.RunTicksSync(15);
        await client.WaitAssertion(() => CheckHud(hostNet, otherNet));

        await server.WaitAssertion(() =>
        {
            var poly = new PolymorphedEvent(host, other, false);
            ents.EventBus.RaiseLocalEvent(host, ref poly, true);
            Assert.That(ents.GetComponent<GuardianSharedComponent>(guardian).Host, Is.EqualTo(other));
        });
        await pair.RunTicksSync(30);
        await client.WaitAssertion(() => CheckHud(otherNet, hostNet));
        await server.WaitAssertion(() => minds.TransferTo(mind, other));
        await pair.RunTicksSync(30);
        await client.WaitAssertion(() =>
        {
            Assert.That(overlays.HasOverlay<EntityHealthBarOverlay>(), Is.False);
            Assert.That(icons.GetStatusIcons(client.EntMan.GetEntity(hostNet)).OfType<HealthIconPrototype>(), Is.Empty);
        });
        await pair.CleanReturnAsync();
    }
}