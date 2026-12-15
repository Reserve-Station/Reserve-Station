// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult.Items;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes;
using Content.Goobstation.Shared._Reserve.BloodCult.Spells;
using Content.Server._Reserve.BloodCult.Gamerule;
using Content.Server.Station.Systems;
using Content.Shared.Actions;
using Content.Shared.Actions.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Inventory;
using Content.Shared.Mind;
using Content.Shared.Station.Components;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._Reserve.BloodCult;

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodCultActionTest
{
    private static readonly ProtoId<BloodRunePrototype> EmpowerRune = "CultRuneEmpower";

    [Test]
    public async Task SpellMenuActionTogglesMindInterface()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true,
            Dirty = true,
            DummyTicker = true,
            InLobby = false,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var actions = server.System<SharedActionsSystem>();
        var ui = server.System<SharedUserInterfaceSystem>();
        var sessions = await server.AddBloodCultTestPlayers(2);

        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var member = em.SpawnEntity("MobHuman", map.GridCoords);
            var outsider = em.SpawnEntity("MobHuman", map.GridCoords);
            var mind = minds.CreateMind(sessions[0].UserId, "Menu tester");
            minds.TransferTo(mind, member);
            minds.TransferTo(minds.CreateMind(sessions[1].UserId, "Outsider"), outsider);
            Assert.That(rules.Convert(rule, member), Is.True);
            var action = em.GetComponent<BloodCultistComponent>(member).SpellsMenuAction!.Value;
            Assert.That(ui.IsUiOpen(mind.Owner, CultSpellsUiKey.Key, member), Is.False);
            var request = new RequestPerformActionEvent(em.GetNetEntity(action));
            Assert.That(actions.TryPerformAction(outsider, request), Is.False);
            Assert.That(ui.IsUiOpen(mind.Owner, CultSpellsUiKey.Key, outsider), Is.False);
            Assert.That(actions.TryPerformAction(member, request), Is.True);
            Assert.That(ui.IsUiOpen(mind.Owner, CultSpellsUiKey.Key, member), Is.True);
            Assert.That(actions.TryPerformAction(member, new RequestPerformActionEvent(em.GetNetEntity(action))), Is.True);
            Assert.That(ui.IsUiOpen(mind.Owner, CultSpellsUiKey.Key, member), Is.False);
        });
        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task JuggernautActionCreatesOwnedBarrierRune()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true,
            Dirty = true,
            DummyTicker = true,
            InLobby = false,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var cult = server.System<BloodCultSystem>();
        var actions = server.System<SharedActionsSystem>();
        var runes = server.System<CultRuneSystem>();
        var rule = EntityUid.Invalid;
        var barrier = new ProtoId<BloodRunePrototype>("CultRuneBarrier");

        await server.WaitAssertion(() =>
        {
            rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var construct = em.SpawnEntity("ConstructJuggernaut", map.GridCoords);
            cult.SetCultRule(construct, rule);
            var action = actions.GetActions(construct).Single(a =>
                em.GetComponent<MetaDataComponent>(a.Owner).EntityPrototype?.ID == "ActionJuggernautSummonBarrierRune");
            var request = new RequestPerformActionEvent(em.GetNetEntity(action.Owner));
            var proto = server.ResolveDependency<IPrototypeManager>().Index(barrier);
            Assert.That(runes.GetRuneCount(rule, proto), Is.Zero);
            // The original initial cooldown is retained; only this test action is reset.
            actions.ClearCooldown(action.Owner);
            Assert.That(actions.TryPerformAction(construct, request), Is.True);
            Assert.That(runes.GetRuneCount(rule, proto), Is.EqualTo(1));
            Assert.That(actions.TryPerformAction(construct, request), Is.False);
            Assert.That(runes.GetRuneCount(rule, proto), Is.EqualTo(1));
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task DaggerDrawsRuneAndRejectsDuplicateAndForeignCult()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true,
            Dirty = true,
            DummyTicker = false,
            InLobby = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var cult = server.System<BloodCultSystem>();
        var hands = server.System<SharedHandsSystem>();
        var stations = server.System<StationSystem>();
        var runes = server.System<CultRuneSystem>();
        var proto = server.ResolveDependency<IPrototypeManager>().Index(EmpowerRune);
        var sessions = await server.AddBloodCultTestPlayers(2);
        EntityUid rule = default;
        EntityUid unfinished = default;

        await server.WaitAssertion(() =>
        {
            var station = em.SpawnEntity(null, MapCoordinates.Nullspace);
            em.EnsureComponent<StationDataComponent>(station);
            stations.AddGridToStation(station, map.GridCoords.EntityId);
            rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var otherRule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            em.GetComponent<BloodCultRuleComponent>(rule).Station = station;
            em.GetComponent<BloodCultRuleComponent>(otherRule).Station = station;
            var member = em.SpawnEntity("MobHuman", map.GridCoords);
            var foreigner = em.SpawnEntity("MobHuman", map.GridCoords);
            minds.TransferTo(minds.CreateMind(sessions[0].UserId, "Rune tester"), member);
            minds.TransferTo(minds.CreateMind(sessions[1].UserId, "Foreign cultist"), foreigner);
            Assert.That(rules.Convert(rule, member), Is.True);
            Assert.That(rules.Convert(otherRule, foreigner), Is.True);
            var dagger = em.SpawnEntity("BloodCultRitualDagger", map.GridCoords);
            var foreignDagger = em.SpawnEntity("BloodCultRitualDagger", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(member, dagger), Is.True);
            Assert.That(hands.TryPickupAnyHand(foreigner, foreignDagger), Is.True);
            Assert.That(em.HasComponent<RuneDrawerComponent>(dagger), Is.True);
            var outsider = em.SpawnEntity("MobHuman", map.GridCoords);
            var seizedDagger = em.SpawnEntity("BloodCultRitualDagger", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(outsider, seizedDagger), Is.True);
            Assert.That(cult.IsCultist(outsider), Is.False);
            var outsiderUi = server.System<SharedUserInterfaceSystem>();
            em.EventBus.RaiseLocalEvent(seizedDagger, new UseInHandEvent(outsider));
            Assert.That(outsiderUi.IsUiOpen(seizedDagger, RuneDrawerBuiKey.Key, outsider), Is.False);
            SelectRune(seizedDagger, outsider);
            Assert.That(runes.GetRuneCount(rule, proto), Is.Zero);

            var finished = runes.TrySpawnRune(member, map.GridCoords.Offset(new System.Numerics.Vector2(5, 0)), EmpowerRune)!.Value;
            var erase = new InteractUsingEvent(outsider, seizedDagger, finished, map.GridCoords);
            em.EventBus.RaiseLocalEvent(finished, erase);
            Assert.That(erase.Handled, Is.False);
            em.DeleteEntity(finished);

            var attack = new AttemptMeleeEvent(outsider, seizedDagger, em.GetComponent<MeleeWeaponComponent>(seizedDagger), false);
            em.EventBus.RaiseLocalEvent(seizedDagger, ref attack);
            Assert.That(attack.Cancelled, Is.True);
            var thrown = new ThrowItemAttemptEvent(outsider);
            em.EventBus.RaiseLocalEvent(seizedDagger, ref thrown);
            Assert.That(thrown.Cancelled, Is.True);

            var cultAttack = new AttemptMeleeEvent(member, dagger, em.GetComponent<MeleeWeaponComponent>(dagger), false);
            em.EventBus.RaiseLocalEvent(dagger, ref cultAttack);
            Assert.That(cultAttack.Cancelled, Is.False);

            // Ordinary station and event loot must retain its normal functionality.
            var ordinaryDagger = em.SpawnEntity("RitualDagger", map.GridCoords);
            Assert.That(em.HasComponent<RuneDrawerComponent>(ordinaryDagger), Is.False);
            Assert.That(em.HasComponent<CultItemComponent>(ordinaryDagger), Is.False);
            var ordinaryAttack = new AttemptMeleeEvent(outsider, ordinaryDagger, em.GetComponent<MeleeWeaponComponent>(ordinaryDagger), false);
            em.EventBus.RaiseLocalEvent(ordinaryDagger, ref ordinaryAttack);
            Assert.That(ordinaryAttack.Cancelled, Is.False);
            var ordinaryThrow = new ThrowItemAttemptEvent(outsider);
            em.EventBus.RaiseLocalEvent(ordinaryDagger, ref ordinaryThrow);
            Assert.That(ordinaryThrow.Cancelled, Is.False);
            foreach (var id in new[] { "EldritchBlade", "UnholyHalberd", "ClothingOuterArmorCult", "ClothingOuterRobesCult", "ClothingHeadHatHoodCulthood" })
                Assert.That(em.HasComponent<CultItemComponent>(em.SpawnEntity(id, map.GridCoords)), Is.False, id);

            var inventory = server.System<InventorySystem>();
            foreach (var (id, slot) in new[]
            {
                ("ClothingOuterCultArmor", "outerClothing"),
                ("ClothingOuterRobesCultTrue", "outerClothing"),
                ("ClothingHeadHelmetCultArmor", "head"),
                ("ClothingHeadHatHoodCultHoodTrue", "head"),
                ("ClothingEyeCultBlindfold", "eyes"),
            })
            {
                var gear = em.SpawnEntity(id, map.GridCoords);
                Assert.That(em.HasComponent<CultItemComponent>(gear), Is.True, id);
                Assert.That(inventory.TryEquip(outsider, gear, slot, silent: true), Is.False, id);
                Assert.That(inventory.TryEquip(member, gear, slot, silent: true), Is.True, id);
                Assert.That(inventory.TryUnequip(member, slot, silent: true, force: true), Is.True, id);
            }
            var ui = server.System<SharedUserInterfaceSystem>();
            var use = new UseInHandEvent(member);
            em.EventBus.RaiseLocalEvent(dagger, use);
            Assert.That(use.Handled, Is.True);
            Assert.That(ui.IsUiOpen(dagger, RuneDrawerBuiKey.Key, member), Is.True);
            SelectRune(dagger, foreigner);
            Assert.That(runes.GetRuneCount(otherRule, proto), Is.Zero);
            SelectRune(dagger, member);
            Assert.That(runes.GetRuneCount(rule, proto), Is.EqualTo(1));
            SelectRune(dagger, member);
            Assert.That(runes.GetRuneCount(rule, proto), Is.EqualTo(1));

            var query = em.EntityQueryEnumerator<CultRuneDrawingComponent>();
            while (query.MoveNext(out var uid, out var drawing))
            {
                if (drawing.Rune == EmpowerRune && cult.GetRule(uid)?.Owner == rule)
                {
                    unfinished = uid;
                    drawing.TimeRemaining = TimeSpan.FromSeconds(0.1);
                    break;
                }
            }
            Assert.That(em.EntityExists(unfinished), Is.True);
            var denied = new InteractUsingEvent(foreigner, foreignDagger, unfinished, map.GridCoords);
            em.EventBus.RaiseLocalEvent(unfinished, denied);
            Assert.That(denied.Handled, Is.False);
            var draw = new InteractUsingEvent(member, dagger, unfinished, map.GridCoords);
            em.EventBus.RaiseLocalEvent(unfinished, draw);
            Assert.That(draw.Handled, Is.True);
            var drawingState = em.GetComponent<CultRuneDrawingComponent>(unfinished);
            Assert.That(drawingState.DrawingUser, Is.EqualTo(member));
            var ally = em.SpawnEntity("MobHuman", map.GridCoords);
            minds.TransferTo(minds.CreateMind(null, "Second rune tester"), ally);
            Assert.That(rules.Convert(rule, ally), Is.True);
            var allyDagger = em.SpawnEntity("BloodCultRitualDagger", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(ally, allyDagger), Is.True);
            var parallel = new InteractUsingEvent(ally, allyDagger, unfinished, map.GridCoords);
            em.EventBus.RaiseLocalEvent(unfinished, parallel);
            Assert.That(parallel.Handled, Is.True);
            Assert.That(drawingState.DrawingUser, Is.EqualTo(member));
        });
        await pair.RunTicksSync(15);
        await server.WaitAssertion(() =>
        {
            Assert.That(em.EntityExists(unfinished), Is.False);
            Assert.That(runes.GetRuneCount(rule, proto), Is.EqualTo(1));
            var query = em.EntityQueryEnumerator<CultRuneComponent>();
            var found = false;
            while (query.MoveNext(out var uid, out _))
                found |= cult.GetRule(uid)?.Owner == rule &&
                    em.GetComponent<MetaDataComponent>(uid).EntityPrototype?.ID == "CultRuneEmpower";
            Assert.That(found, Is.True);
        });
        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();

        void SelectRune(EntityUid dagger, EntityUid actor)
        {
            em.EventBus.RaiseLocalEvent(dagger, new RuneDrawerSelectedMessage(EmpowerRune)
            {
                Actor = actor,
                UiKey = RuneDrawerBuiKey.Key,
            }, true);
        }
    }
}
