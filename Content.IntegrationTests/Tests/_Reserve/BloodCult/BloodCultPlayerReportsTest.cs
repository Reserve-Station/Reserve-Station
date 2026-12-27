// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Client._Reserve.BloodCult.NameSelector;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.Empower;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes;
using Content.Goobstation.Shared._Reserve.Items;
using Content.Server._Reserve.BloodCult.Gamerule;
using Content.Server.Station.Systems;
using Content.Shared.Actions;
using Content.Shared.CombatMode;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction.Events;
using Content.Shared.Mind;
using Content.Shared.Stacks;
using Content.Shared.Station.Components;
using Content.Shared.StatusIcon;
using Content.Shared.StatusIcon.Components;
using Content.Shared.Weapons.Melee;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Map;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._Reserve.BloodCult;

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodCultPlayerReportsTest
{
    private static readonly EntProtoId TransmuteAction = "ActionBloodCultTwistedConstruction";
    private static readonly ProtoId<BloodRunePrototype> OfferingRune = "CultRuneOffering";
    private static readonly ProtoId<BloodRunePrototype> ApocalypseRune = "CultRuneApocalypse";
    private static readonly ProtoId<BloodRunePrototype> RendingRune = "CultRuneDimensionalRending";

    private static PoolSettings Settings() => new()
    {
        Connected = true,
        Dirty = true,
        DummyTicker = false,
        InLobby = true,
    };

    [Test]
    public async Task RecruitedClientReceivesExistingCultIconsAndLosesThemAfterDeconversion()
    {
        await using var pair = await PoolManager.GetServerClient(Settings());
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var cult = server.System<BloodCultSystem>();
        var sessions = await server.AddBloodCultTestPlayers(3);
        EntityUid rule = default, viewer = default, recruited = default;
        NetEntity netLeader = default, netMember = default, netRival = default, netRecruited = default;

        await server.WaitAssertion(() =>
        {
            rule = em.Spawn("BloodCult", MapCoordinates.Nullspace);
            var rival = em.Spawn("BloodCult", MapCoordinates.Nullspace);
            var leader = Spawn(sessions[0].UserId, "Leader");
            var member = Spawn(sessions[1].UserId, "Member");
            var foreigner = Spawn(sessions[2].UserId, "Rival");
            Assert.That(rules.Convert(rule, leader), Is.True);
            em.EnsureComponent<BloodCultLeaderComponent>(leader);
            Assert.That(rules.Convert(rule, member), Is.True);
            Assert.That(rules.Convert(rival, foreigner), Is.True);
            viewer = em.SpawnAtPosition("MobHuman", map.GridCoords);
            minds.TransferTo(minds.GetOrCreateMind(pair.Player!.UserId), viewer);
            recruited = em.SpawnAtPosition("MobHuman", map.GridCoords);
            minds.TransferTo(minds.CreateMind(null, "New recruit"), recruited);
            netLeader = em.GetNetEntity(leader);
            netMember = em.GetNetEntity(member);
            netRival = em.GetNetEntity(foreigner);
            netRecruited = em.GetNetEntity(recruited);
        });
        await pair.RunTicksSync(30);
        await CheckIcons(false, false);

        await server.WaitAssertion(() => Assert.That(rules.Convert(rule, viewer), Is.True));
        await pair.RunTicksSync(30);
        await CheckIcons(true, false);

        await server.WaitAssertion(() => Assert.That(rules.Convert(rule, recruited), Is.True));
        await pair.RunTicksSync(30);
        await CheckIcons(true, true);

        var username = pair.Player!.Name;
        var net = pair.Client.ResolveDependency<IClientNetManager>();
        await pair.Client.WaitPost(() => net.ClientDisconnect("Reconnect test"));
        await pair.RunTicksSync(20);
        pair.Client.SetConnectTarget(server);
        await pair.Client.WaitPost(() => net.ClientConnect(null!, 0, username));
        await pair.RunTicksSync(30);
        await CheckIcons(true, true);

        EntityUid mind = default;
        await server.WaitAssertion(() =>
        {
            mind = minds.GetOrCreateMind(pair.Player!.UserId);
            minds.TransferTo(mind, em.SpawnAtPosition("MobHuman", map.GridCoords));
        });
        await pair.RunTicksSync(30);
        await CheckIcons(false, false);
        await server.WaitAssertion(() => minds.TransferTo(mind, viewer));
        await pair.RunTicksSync(30);
        await CheckIcons(true, true);

        await server.WaitAssertion(() => cult.Deconvert(viewer));
        await pair.RunTicksSync(30);
        await CheckIcons(false, false);

        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();

        EntityUid Spawn(NetUserId user, string name)
        {
            var mob = em.SpawnAtPosition("MobHuman", map.GridCoords);
            minds.TransferTo(minds.CreateMind(user, name), mob);
            return mob;
        }

        async Task CheckIcons(bool own, bool newRecruit)
        {
            await server.WaitAssertion(() =>
            {
                var leader = em.GetComponent<BloodCultLeaderComponent>(em.GetEntity(netLeader));
                var rival = em.GetComponent<BloodCultMemberComponent>(em.GetEntity(netRival));
                Assert.That(em.CanGetComponentState(em.EventBus, leader, pair.Player!), Is.EqualTo(own));
                Assert.That(em.CanGetComponentState(em.EventBus, rival, pair.Player!), Is.False);
            });
            await pair.Client.WaitAssertion(() =>
            {
                var client = pair.Client.EntMan;
                var rival = client.GetEntity(netRival);
                Assert.That(client.EntityExists(rival), Is.True);
                Assert.That(client.HasComponent<BloodCultMemberComponent>(rival), Is.False);
                Assert.That(client.HasComponent<BloodCultistComponent>(rival), Is.False);
                Assert.That(HasIcon(netLeader, "BloodCultLeader"), Is.EqualTo(own));
                Assert.That(HasIcon(netMember, "BloodCultMember"), Is.EqualTo(own));
                Assert.That(HasIcon(netRival, "BloodCultMember"), Is.False);
                Assert.That(HasIcon(netRecruited, "BloodCultMember"), Is.EqualTo(newRecruit));

                bool HasIcon(NetEntity net, string id)
                {
                    var entity = client.GetEntity(net);
                    var ev = new GetStatusIconsEvent(entity, new());
                    client.EventBus.RaiseLocalEvent(entity, ref ev, true);
                    return ev.StatusIcons.OfType<FactionIconPrototype>().Any(icon => icon.ID == id);
                }
            });
        }
    }

    [TestCase("SheetPlasteel1", 1, false)]
    [TestCase("SheetPlasteel10", 10, false)]
    [TestCase("SheetPlasteel", 30, false)]
    [TestCase("SheetPlasteel1", 1, true)]
    [TestCase("SheetPlasteel10", 10, true)]
    [TestCase("SheetPlasteel", 30, true)]
    public async Task TwistedConstructionActionPreservesPlasteelStack(string prototype, int expectedCount, bool held)
    {
        await using var pair = await PoolManager.GetServerClient(Settings());
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var actions = server.System<SharedActionsSystem>();
        EntityUid user = default, target = default, action = default;

        await server.WaitAssertion(() =>
        {
            var rule = em.Spawn("BloodCult", MapCoordinates.Nullspace);
            user = em.SpawnAtPosition("MobHuman", map.GridCoords);
            var mind = minds.CreateMind(null, "Transmutation tester");
            minds.TransferTo(mind, user);
            Assert.That(server.System<BloodCultRuleSystem>().Convert(rule, user), Is.True);
            target = em.SpawnAtPosition(prototype, map.GridCoords);
            Assert.That(em.GetComponent<StackComponent>(target).Count, Is.EqualTo(expectedCount));
            if (held)
                Assert.That(server.System<SharedHandsSystem>().TryPickupAnyHand(user, target), Is.True);
            action = actions.AddAction(user, TransmuteAction, container: mind)!.Value;
            actions.ClearCooldown(action);
            Assert.That(actions.TryPerformAction(user, new RequestPerformActionEvent(em.GetNetEntity(action), em.GetNetEntity(target))), Is.True);
        });
        await pair.RunTicksSync(240);
        await server.WaitAssertion(() =>
        {
            Assert.That(em.EntityExists(target), Is.False);
            Assert.That(em.EntityExists(action), Is.False);
            var query = em.EntityQueryEnumerator<StackComponent, MetaDataComponent>();
            var count = 0;
            while (query.MoveNext(out _, out var stack, out var metadata))
            {
                if (metadata.EntityPrototype?.ID == "RunedMetal1")
                    count += stack.Count;
            }
            Assert.That(count, Is.EqualTo(expectedCount), "Every plasteel sheet must become one runed metal sheet.");
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task TeleportNameWindowShowsLocalizedTextAndRejectsInvalidInput()
    {
        await using var pair = await PoolManager.GetServerClient(Settings());
        await pair.Client.WaitAssertion(() =>
        {
            using var window = new NameSelectorWindow();
            var name = window.FindControl<LineEdit>("NameEdit");
            var accept = window.FindControl<Button>("AcceptButton");
            Assert.That(window.Title, Is.EqualTo(Loc.GetString("cult-teleport-name-title")));
            Assert.That(window.Title, Is.Not.EqualTo("cult-teleport-name-title"));
            Assert.That(name.PlaceHolder, Is.EqualTo(Loc.GetString("cult-teleport-name-placeholder")));
            Assert.That(name.PlaceHolder, Is.Not.EqualTo("cult-teleport-name-placeholder"));
            Assert.That(accept.Text, Is.EqualTo(Loc.GetString("cult-teleport-name-accept")));
            Assert.That(accept.Text, Is.Not.EqualTo("cult-teleport-name-accept"));
            Assert.That(accept.Disabled, Is.True);
            name.SetText("   ", invokeEvent: true);
            Assert.That(accept.Disabled, Is.True);
            name.SetText(new string('x', 64), invokeEvent: true);
            Assert.That(accept.Disabled, Is.False);
            name.SetText("Engineering", invokeEvent: true);
            Assert.That(accept.Disabled, Is.False);
            name.SetText(new string('x', 65), invokeEvent: true);
            Assert.That(accept.Disabled, Is.True);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task TwistedConstructionRejectsOrdinarySteel()
    {
        await using var pair = await PoolManager.GetServerClient(Settings());
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var actions = server.System<SharedActionsSystem>();
        await server.WaitAssertion(() =>
        {
            var rule = em.Spawn("BloodCult", MapCoordinates.Nullspace);
            var user = em.SpawnAtPosition("MobHuman", map.GridCoords);
            var mind = minds.CreateMind(null, "Steel tester");
            minds.TransferTo(mind, user);
            Assert.That(server.System<BloodCultRuleSystem>().Convert(rule, user), Is.True);
            var steel = em.SpawnAtPosition("SheetSteel", map.GridCoords);
            var action = actions.AddAction(user, TransmuteAction, container: mind)!.Value;
            actions.ClearCooldown(action);
            Assert.That(actions.TryPerformAction(user, new RequestPerformActionEvent(em.GetNetEntity(action), em.GetNetEntity(steel))), Is.False);
            Assert.That(em.EntityExists(steel), Is.True);
            Assert.That(em.EntityExists(action), Is.True);
            var valid = em.SpawnAtPosition("SheetPlasteel1", map.GridCoords);
            Assert.That(actions.TryPerformAction(user, new RequestPerformActionEvent(em.GetNetEntity(action), em.GetNetEntity(valid))), Is.True);
        });
        await pair.CleanReturnAsync();
    }

    [TestCase(false, 3)]
    [TestCase(true, 1)]
    public async Task RuneSelectionKeepsPositiveDrawingTime(bool empowered, int seconds)
    {
        await using var pair = await PoolManager.GetServerClient(Settings());
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();

        await server.WaitAssertion(() =>
        {
            var station = em.Spawn(null, MapCoordinates.Nullspace);
            em.EnsureComponent<StationDataComponent>(station);
            server.System<StationSystem>().AddGridToStation(station, map.Grid.Owner);
            var rule = em.Spawn("BloodCult", MapCoordinates.Nullspace);
            em.GetComponent<BloodCultRuleComponent>(rule).Station = station;
            var user = em.SpawnAtPosition("MobHuman", map.GridCoords);
            minds.TransferTo(minds.GetOrCreateMind(pair.Player!.UserId), user);
            Assert.That(server.System<BloodCultRuleSystem>().Convert(rule, user), Is.True);
            if (empowered)
                em.EnsureComponent<BloodCultEmpoweredComponent>(user);
            var dagger = em.SpawnAtPosition("BloodCultRitualDagger", map.GridCoords);
            Assert.That(server.System<SharedHandsSystem>().TryPickupAnyHand(user, dagger), Is.True);
            em.EventBus.RaiseLocalEvent(dagger, new UseInHandEvent(user));
            em.EventBus.RaiseLocalEvent(dagger, new RuneDrawerSelectedMessage(OfferingRune)
            {
                Actor = user,
                UiKey = RuneDrawerBuiKey.Key
            });
            var query = em.EntityQueryEnumerator<CultRuneDrawingComponent>();
            Assert.That(query.MoveNext(out _, out var drawing), Is.True);
            Assert.That(drawing.TimeRemaining, Is.EqualTo(TimeSpan.FromSeconds(seconds)));
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task CultDaggerEnforcesOneSecondBetweenHits()
    {
        await using var pair = await PoolManager.GetServerClient(Settings());
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var melee = server.System<SharedMeleeWeaponSystem>();
        var timing = server.ResolveDependency<IGameTiming>();
        EntityUid user = default, dagger = default, target = default;
        await server.WaitAssertion(() =>
        {
            user = em.SpawnAtPosition("MobHuman", map.GridCoords);
            var minds = server.System<SharedMindSystem>();
            minds.TransferTo(minds.CreateMind(null, "Dagger tester"), user);
            var rule = em.Spawn("BloodCult", MapCoordinates.Nullspace);
            Assert.That(server.System<BloodCultRuleSystem>().Convert(rule, user), Is.True);
            target = em.SpawnAtPosition("MobHuman", map.GridCoords);
            dagger = em.SpawnAtPosition("BloodCultRitualDagger", map.GridCoords);
            Assert.That(server.System<SharedHandsSystem>().TryPickupAnyHand(user, dagger), Is.True);
            server.System<SharedCombatModeSystem>().SetInCombatMode(user, true);
        });
        await pair.RunTicksSync(90);
        await server.WaitAssertion(() =>
        {
            var weapon = em.GetComponent<MeleeWeaponComponent>(dagger);
            Assert.That(melee.AttemptLightAttack(user, dagger, weapon, target), Is.True);
            Assert.That(weapon.NextAttack - timing.CurTime, Is.EqualTo(TimeSpan.FromSeconds(1)));
            Assert.That(melee.AttemptLightAttack(user, dagger, weapon, target), Is.False);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task DaggerAndRuneBalanceOnlyChangesCultContent()
    {
        await using var pair = await PoolManager.GetServerClient(Settings());
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var dagger = em.SpawnAtPosition("BloodCultRitualDagger", map.GridCoords);
            var ordinary = em.SpawnAtPosition("RitualDagger", map.GridCoords);
            var aura = em.SpawnAtPosition("StunningAura", map.GridCoords);
            Assert.That(em.GetComponent<MeleeWeaponComponent>(dagger).AttackRate, Is.EqualTo(1f));
            Assert.That(em.GetComponent<MeleeWeaponComponent>(dagger).Damage.DamageDict["Slash"].Float(), Is.EqualTo(12f));
            Assert.That(em.GetComponent<MeleeWeaponComponent>(ordinary).AttackRate, Is.EqualTo(1.5f));
            Assert.That(em.HasComponent<BlockContextMenuComponent>(aura), Is.False);
            var prototypes = server.ResolveDependency<IPrototypeManager>();
            var rune = prototypes.Index(OfferingRune);
            Assert.That(rune.DrawTime, Is.EqualTo(TimeSpan.FromSeconds(3)));
            Assert.That(rune.DrawDamage.DamageDict["Slash"].Float(), Is.EqualTo(10f));
            Assert.That(prototypes.Index(ApocalypseRune).DrawTime, Is.EqualTo(TimeSpan.FromSeconds(40)));
            Assert.That(prototypes.Index(ApocalypseRune).DrawDamage.DamageDict["Slash"].Float(), Is.EqualTo(20f));
            Assert.That(prototypes.Index(RendingRune).DrawTime, Is.EqualTo(TimeSpan.FromSeconds(40)));
            Assert.That(prototypes.Index(RendingRune).DrawDamage.DamageDict["Slash"].Float(), Is.EqualTo(50f));
        });
        await pair.CleanReturnAsync();
    }
}
