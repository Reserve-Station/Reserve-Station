// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.BloodRites;
using Content.Goobstation.Shared._Reserve.BloodCult.Spells;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server._Reserve.BloodCult.Gamerule;
using Content.Shared.Actions;
using Content.Shared.Charges.Systems;
using Content.Shared.Input;
using Content.Shared.Mind;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.BloodCult;

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodRitesHandRegressionTest : InteractionTest
{
    private static readonly EntProtoId BloodRitesAction = "ActionBloodCultBloodRites";
    private static readonly EntProtoId DaggerAction = "ActionBloodCultSummonRitualDagger";
    protected override string PlayerPrototype => "MobHuman";

    [Test]
    public async Task StunningAuraRequiresFreeHandButOrdinaryDaggerDoesNot()
    {
        EntityUid action = default, filler = default, aura = default, mind = default, outsider = default;
        var actions = SEntMan.System<SharedActionsSystem>();
        var charges = SEntMan.System<SharedChargesSystem>();
        NetEntity netMind = default;
        var index = -1;
        await Server.WaitAssertion(() =>
        {
            var rule = SEntMan.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var minds = SEntMan.System<SharedMindSystem>();
            mind = minds.GetOrCreateMind(ServerSession.UserId);
            minds.TransferTo(mind, SPlayer);
            Assert.That(SEntMan.System<BloodCultRuleSystem>().Convert(rule, SPlayer), Is.True);
            var coords = SEntMan.GetComponent<TransformComponent>(SPlayer).Coordinates;
            filler = SEntMan.SpawnEntity("Crowbar", coords);
            Assert.That(HandSys.TryPickupAnyHand(SPlayer, filler), Is.True);
            Assert.That(HandSys.TryPickupAnyHand(SPlayer, SEntMan.SpawnEntity("Crowbar", coords)), Is.True);
            outsider = SEntMan.SpawnEntity("MobHuman", coords);
            var spells = SEntMan.GetComponent<BloodCultSpellsComponent>(mind);
            spells.SpellCreationTime = TimeSpan.FromSeconds(0.1);
            spells.SpellCreatingDamage = 0;
            netMind = SEntMan.GetNetEntity(mind);
            index = spells.AvailableActions.FindIndex(x => x.Id == "ActionBloodCultStun");
            Assert.That(index, Is.GreaterThanOrEqualTo(0));
        });
        await RunTicks(15);
        await Server.WaitAssertion(() =>
        {
            Request(SEntMan.GetComponent<BloodCultistComponent>(SPlayer).SpellsMenuAction!.Value);
            Assert.That(SUiSys.IsUiOpen(mind, CultSpellsUiKey.Key, SPlayer), Is.True);
        });
        await RunTicks(10);
        Assert.That(TryGetBui(CultSpellsUiKey.Key, out var bui, netMind), Is.True);
        await Client.WaitPost(() =>
        {
            bui!.SendPredictedMessage(new CultSpellSelectedMessage(index));
            bui.Close();
        });
        await RunTicks(15);
        await Server.WaitAssertion(() =>
        {
            var spells = SEntMan.GetComponent<BloodCultSpellsComponent>(mind);
            action = spells.ActiveSpells.Single();
            Assert.That(charges.GetCurrentCharges(action), Is.EqualTo(1));
            Request(action);
            Request(action);
            Assert.That(Find("StunningAura"), Is.Empty);
            Assert.That(charges.GetCurrentCharges(action), Is.EqualTo(1));
            Assert.That(spells.ActiveSpells, Does.Contain(action));

            // Normal items are deliberately allowed to materialize on the floor.
            var before = Find("BloodCultRitualDagger").Length;
            Request(actions.AddAction(SPlayer, DaggerAction.Id)!.Value);
            Assert.That(Find("BloodCultRitualDagger").Length, Is.EqualTo(before + 1));
            Assert.That(HandSys.EnumerateHeld(SPlayer).Any(uid => Proto(uid) == "BloodCultRitualDagger"), Is.False);
            Assert.That(HandSys.TryDrop(SPlayer, filler), Is.True);
            Request(action);
            aura = Find("StunningAura").Single();
            Assert.That(HandSys.IsHolding(SPlayer, aura, out var hand), Is.True);
            Assert.That(spells.ActiveSpells, Is.Empty, "A successful cast frees the prepared slot.");
            Assert.That(HandSys.TryPickupAnyHand(outsider, aura), Is.False, "A held aura cannot be taken by another player.");
            HandSys.TrySetActiveHand(SPlayer, hand);
        });

        await RunTicks(5);
        await PressKey(ContentKeyFunctions.Drop);
        await RunTicks(10);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.EntityExists(aura), Is.False);
            Assert.That(Find("StunningAura"), Is.Empty);
        });

        void Request(EntityUid uid) => actions.TryPerformAction(SPlayer, new RequestPerformActionEvent(SEntMan.GetNetEntity(uid)));
        string? Proto(EntityUid uid) => SEntMan.GetComponent<MetaDataComponent>(uid).EntityPrototype?.ID;
        EntityUid[] Find(string id) => SEntMan.EntityQuery<MetaDataComponent>(true)
            .Where(meta => meta.EntityPrototype?.ID == id)
            .Select(meta => meta.Owner).ToArray();
    }

    [TestCase("StunningAura", false)]
    [TestCase("BloodBoltBarrage", false)]
    [TestCase("BloodCultRitualDagger", true)]
    public async Task RemovingHandOnlyDispersesHandBoundCultItems(string prototype, bool survives)
    {
        EntityUid item = default, outsider = default;
        await Server.WaitAssertion(() =>
        {
            var rule = SEntMan.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var minds = SEntMan.System<SharedMindSystem>();
            minds.TransferTo(minds.GetOrCreateMind(ServerSession.UserId), SPlayer);
            Assert.That(SEntMan.System<BloodCultRuleSystem>().Convert(rule, SPlayer), Is.True);
            var coords = SEntMan.GetComponent<TransformComponent>(SPlayer).Coordinates;
            outsider = SEntMan.SpawnEntity("MobHuman", coords);
            item = SEntMan.SpawnEntity(prototype, coords);
            Assert.That(HandSys.TryPickupAnyHand(SPlayer, item), Is.True);
            Assert.That(HandSys.IsHolding(SPlayer, item, out var hand), Is.True);
            HandSys.RemoveHand(SPlayer, hand);
        });
        await RunTicks(10);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.EntityExists(item), Is.EqualTo(survives));
            if (survives)
                Assert.That(HandSys.TryPickupAnyHand(outsider, item), Is.True);
        });
    }

    [Test]
    public async Task BloodRitesOnlyCreatesHeldAurasAndDoesNotWasteCharges()
    {
        EntityUid action = default, firstFiller = default, secondFiller = default;
        EntityUid firstAura = default, secondAura = default;
        var actions = SEntMan.System<SharedActionsSystem>();
        var charges = SEntMan.System<SharedChargesSystem>();
        var initial = 0;
        await Server.WaitAssertion(() =>
        {
            var rule = SEntMan.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var minds = SEntMan.System<SharedMindSystem>();
            minds.TransferTo(minds.GetOrCreateMind(ServerSession.UserId), SPlayer);
            Assert.That(SEntMan.System<BloodCultRuleSystem>().Convert(rule, SPlayer), Is.True);
            action = actions.AddAction(SPlayer, BloodRitesAction.Id)!.Value;
            initial = charges.GetCurrentCharges(action);
            Assert.That(initial, Is.EqualTo(5));
            firstFiller = SEntMan.SpawnEntity("Crowbar", TargetPosition());
            secondFiller = SEntMan.SpawnEntity("Crowbar", TargetPosition());
            Assert.That(HandSys.TryPickupAnyHand(SPlayer, firstFiller), Is.True);
            Assert.That(HandSys.TryPickupAnyHand(SPlayer, secondFiller), Is.True);
            Assert.That(HandSys.GetEmptyHandCount(SPlayer), Is.Zero);
            Request();
            AssertAuras(0, initial);
            Request();
            AssertAuras(0, initial);
            Assert.That(HandSys.TryDrop(SPlayer, firstFiller), Is.True);
            Request();
            AssertAuras(1, initial - 1);
            firstAura = HandSys.EnumerateHeld(SPlayer).Single(SEntMan.HasComponent<BloodRitesAuraComponent>);
            Assert.That(HandSys.TryDrop(SPlayer, secondFiller), Is.True);
            Request();
            AssertAuras(1, initial - 1); // The original cooldown still applies to successful casts.
            Assert.That(HandSys.TryPickupAnyHand(SPlayer, secondFiller), Is.True);
        });
        await RunSeconds(4);
        await Server.WaitAssertion(() =>
        {
            Request();
            AssertAuras(1, initial - 1);
            Assert.That(HandSys.TryDrop(SPlayer, secondFiller), Is.True);
            Request();
            AssertAuras(2, initial - 2);
            secondAura = HandSys.EnumerateHeld(SPlayer).Single(uid => uid != firstAura && SEntMan.HasComponent<BloodRitesAuraComponent>(uid));
        });
        await RunSeconds(4);
        await Server.WaitAssertion(() =>
        {
            Request();
            AssertAuras(2, initial - 2);
            Assert.That(HandSys.IsHolding(SPlayer, firstAura, out var hand), Is.True);
            HandSys.TrySetActiveHand(SPlayer, hand);
        });
        await RunTicks(5);
        // Use the real client's drop key. The existing DeleteOnDropAttempt behavior must stay intact.
        await PressKey(ContentKeyFunctions.Drop);
        await RunTicks(10);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.EntityExists(firstAura), Is.False);
            Assert.That(HandSys.IsHolding(SPlayer, secondAura), Is.True);
            AssertAuras(1, initial - 2);
            // Forced removal (e.g. losing a limb) also deletes the remaining aura.
            Assert.That(HandSys.IsHolding(SPlayer, secondAura, out var remainingHand), Is.True);
            HandSys.RemoveHand(SPlayer, remainingHand);
        });
        await RunTicks(10);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.EntityExists(secondAura), Is.False);
            AssertAuras(0, initial - 2);
        });

        EntityCoordinates TargetPosition() => SEntMan.GetComponent<TransformComponent>(SPlayer).Coordinates;

        void Request()
        {
            // Same action request as the action button. Handled=false is permitted by TryPerformAction.
            actions.TryPerformAction(SPlayer, new RequestPerformActionEvent(SEntMan.GetNetEntity(action)));
        }

        void AssertAuras(int count, int expectedCharges)
        {
            var auras = SEntMan.EntityQuery<BloodRitesAuraComponent>().ToArray();
            Assert.That(auras, Has.Length.EqualTo(count), "A full hand must never create a loose aura.");
            Assert.That(auras.All(aura => HandSys.IsHolding(SPlayer, aura.Owner)), Is.True);
            Assert.That(charges.GetCurrentCharges(action), Is.EqualTo(expectedCharges));
        }
    }
}
