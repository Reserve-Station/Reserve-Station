// SPDX-License-Identifier: AGPL-3.0-or-later
using System.Linq;
using System.Numerics;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.Spells;
using Content.Goobstation.Shared._Reserve.BloodCult.TouchSpells;
using Content.Goobstation.Common.BlockTeleport;
using Content.Goobstation.Common.Religion;
using Content.Shared.EntityConditions;
using Content.Shared.Damage.Components;
using Content.Shared.Standing;
using Content.Shared.Gravity;
using Content.Goobstation.Shared._Reserve.Items;
using Content.Goobstation.Shared._Reserve.Parry;
using Content.Server._Reserve.BloodCult.Gamerule;
using Content.Shared.Actions;
using Content.Shared.Charges.Systems;
using Content.Shared.Cuffs.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Mind;
using Content.Shared.Speech.Muting;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Weapons.Reflect;
using Robust.Shared.Audio.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._Reserve.BloodCult;

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodCultWeaponTest
{
    [Test]
    public async Task BloodSpearRecallTransfersOwnershipAndRejectsOldOwner()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, InLobby = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var hands = server.System<SharedHandsSystem>();
        var actions = server.System<SharedActionsSystem>();
        var transform = server.System<SharedTransformSystem>();

        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var first = em.SpawnEntity("MobHuman", map.GridCoords);
            var second = em.SpawnEntity("MobHuman", map.GridCoords);
            foreach (var member in new[] { first, second })
            {
                minds.TransferTo(minds.CreateMind(null, "Spear tester"), member);
                Assert.That(rules.Convert(rule, member), Is.True);
            }

            var spear = em.SpawnEntity("BloodSpear", map.GridCoords);
            var recall = em.GetComponent<RecallableItemComponent>(spear);
            Assert.That(hands.TryPickupAnyHand(first, spear), Is.True);
            Assert.That(recall.User, Is.EqualTo(first));
            Assert.That(recall.Action, Is.Not.Null);
            var action = recall.Action!.Value;
            Assert.That(hands.TryDrop(first, spear), Is.True);
            transform.SetCoordinates(spear, map.GridCoords.Offset(new Vector2(5, 0)));
            Assert.That(actions.TryPerformAction(second, new RequestPerformActionEvent(em.GetNetEntity(action))), Is.False);
            Assert.That(actions.GetActions(first).Any(a => a.Owner == action), Is.True, "Recall action must survive dropping the spear");
            Assert.That(actions.TryPerformAction(first, new RequestPerformActionEvent(em.GetNetEntity(action))), Is.True);
            Assert.That(hands.IsHolding(first, spear, out _), Is.True);

            Assert.That(hands.TryDrop(first, spear), Is.True);
            Assert.That(hands.TryPickupAnyHand(second, spear), Is.True);
            Assert.That(recall.User, Is.EqualTo(second));
            Assert.That(actions.GetActions(first).Any(a => a.Owner == action), Is.False);
            Assert.That(hands.TryDrop(second, spear), Is.True);
            actions.ClearCooldown(recall.Action);
            Assert.That(actions.TryPerformAction(first, new RequestPerformActionEvent(em.GetNetEntity(recall.Action!.Value))), Is.False);
            Assert.That(actions.TryPerformAction(second, new RequestPerformActionEvent(em.GetNetEntity(recall.Action!.Value))), Is.True);
            Assert.That(hands.IsHolding(second, spear, out _), Is.True);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task MirrorShieldParriesAndReflectsOnlySupportedAttacksUntilExhausted()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, InLobby = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var hands = server.System<SharedHandsSystem>();
        var parry = server.System<ParrySystem>();
        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var defender = em.SpawnEntity("MobHuman", map.GridCoords);
            var attacker = em.SpawnEntity("MobHuman", map.GridCoords);
            minds.TransferTo(minds.CreateMind(null, "Parry tester"), defender);
            Assert.That(rules.Convert(rule, defender), Is.True);
            var shield = em.SpawnEntity("MirrorShieldCult", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(defender, shield), Is.True);
            var reflector = (shield, em.GetComponent<ParryComponent>(shield));
            var aura = em.SpawnEntity("StunningAura", map.GridCoords);
            Assert.That(em.GetComponent<MeleeWeaponComponent>(aura).CanBeParried, Is.False);
            var touch = new BeforeHarmfulActionEvent(attacker, HarmfulActionType.Harm, aura);
            em.EventBus.RaiseLocalEvent(defender, touch);
            Assert.That(touch.Cancelled, Is.False);
            var melee = new BeforeHarmfulActionEvent(attacker, HarmfulActionType.Harm);
            em.EventBus.RaiseLocalEvent(defender, melee);
            Assert.That(melee.Cancelled, Is.True);
            var exhaustion = em.GetComponent<ParryExhaustionComponent>(defender);
            Assert.That(exhaustion.Exhaustion, Is.GreaterThan(0f));
            var second = new BeforeHarmfulActionEvent(attacker, HarmfulActionType.Harm);
            em.EventBus.RaiseLocalEvent(defender, second);
            Assert.That(second.Cancelled, Is.False);

            Assert.That(parry.TryReflectHitscan(reflector, defender, attacker, aura, Vector2.UnitX, ReflectType.NonEnergy, out _), Is.False);
            Assert.That(parry.TryReflectHitscan(reflector, defender, attacker, aura, Vector2.UnitX, ReflectType.Energy, out var direction), Is.True);
            Assert.That(direction, Is.Not.Null);
            var successes = 1;
            while (successes < 20 && parry.TryReflectHitscan(reflector, defender, attacker, aura, Vector2.UnitX, ReflectType.Energy, out _))
                successes++;
            Assert.That(successes, Is.LessThan(20));
            Assert.That(exhaustion.Exhaustion, Is.LessThanOrEqualTo(1f));
            Assert.That(parry.TryReflectHitscan(reflector, defender, attacker, aura, Vector2.UnitX, ReflectType.Energy, out _), Is.False);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task WhetstoneConsumesOnceAndIncreasesDamage()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, InLobby = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var hands = server.System<SharedHandsSystem>();
        EntityUid member = default, sword = default, stone = default;
        float oldDamage = 0;
        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            member = em.SpawnEntity("MobHuman", map.GridCoords);
            minds.TransferTo(minds.CreateMind(null, "Sharpening tester"), member);
            Assert.That(rules.Convert(rule, member), Is.True);
            sword = em.SpawnEntity("EldritchLongsword", map.GridCoords);
            stone = em.SpawnEntity("WhetstoneCult", map.GridCoords);
            oldDamage = em.GetComponent<MeleeWeaponComponent>(sword).Damage.GetTotal().Float();
            em.GetComponent<CultWhetstoneComponent>(stone).SharpenTime = TimeSpan.FromSeconds(0.1);
            Assert.That(hands.TryPickupAnyHand(member, stone), Is.True);
            var ev = new AfterInteractEvent(member, stone, sword, map.GridCoords, true);
            em.EventBus.RaiseLocalEvent(stone, ev);
            Assert.That(ev.Handled, Is.True);
        });
        await pair.RunTicksSync(15);
        await server.WaitAssertion(() =>
        {
            Assert.That(em.EntityExists(stone), Is.False);
            Assert.That(em.HasComponent<CultSharpenedComponent>(sword), Is.True);
            var newDamage = em.GetComponent<MeleeWeaponComponent>(sword).Damage.GetTotal().Float();
            Assert.That(newDamage, Is.EqualTo(oldDamage + MathF.Min(4f, oldDamage * 0.3f)).Within(0.02f));
            var second = em.SpawnEntity("WhetstoneCult", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(member, second), Is.True);
            var ev = new AfterInteractEvent(member, second, sword, map.GridCoords, true);
            em.EventBus.RaiseLocalEvent(second, ev);
            Assert.That(ev.Handled, Is.False);
            Assert.That(em.EntityExists(second), Is.True);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task StunMarkAndShacklesRequireRealCultAttack()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, InLobby = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var hands = server.System<SharedHandsSystem>();
        var actions = server.System<SharedActionsSystem>();
        var charges = server.System<SharedChargesSystem>();
        var member = default(EntityUid);
        var target = default(EntityUid);
        EntityUid aura = default;
        await server.WaitAssertion(() =>
        {
            var gravity = em.EnsureComponent<GravityComponent>(map.Grid.Owner);
            gravity.Inherent = true;
            gravity.Enabled = true;
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            member = em.SpawnEntity("MobHuman", map.GridCoords);
            target = em.SpawnEntity("MobHuman", map.GridCoords);
            var ally = em.SpawnEntity("MobHuman", map.GridCoords);
            var gravitySystem = server.System<SharedGravitySystem>();
            gravitySystem.RefreshWeightless(target);
            Assert.That(gravitySystem.IsWeightless(target), Is.False, "Station gravity is required for knockdown");
            foreach (var uid in new[] { member, ally })
            {
                minds.TransferTo(minds.CreateMind(null, "Stun tester"), uid);
                Assert.That(rules.Convert(rule, uid), Is.True);
            }

            aura = em.SpawnEntity("StunningAura", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(member, aura), Is.True);
            var forbidden = new AfterInteractEvent(member, aura, ally, map.GridCoords, true);
            em.EventBus.RaiseLocalEvent(aura, forbidden);
            Assert.That(forbidden.Handled, Is.False);
            var effectComp = em.GetComponent<TouchSpellEffectsComponent>(aura);
            var protection = new BeforeCastTouchSpellEvent(target);
            em.EventBus.RaiseLocalEvent(target, protection, true);
            Assert.That(protection.Cancelled, Is.False);
            Assert.That(server.System<SharedEntityConditionsSystem>().TryConditions(target, effectComp.Conditions), Is.True);
            Assert.That(effectComp.Effects, Is.Not.Null.And.Not.Empty);
            var ev = new AfterInteractEvent(member, aura, target, map.GridCoords, true);
            em.EventBus.RaiseLocalEvent(aura, ev);
            Assert.That(ev.Handled, Is.True);
            Assert.That(em.GetComponent<TouchSpellComponent>(aura).Consumed, Is.True);
            // A second interaction in the same tick must not reapply the one-use aura.
            var repeated = new AfterInteractEvent(member, aura, target, map.GridCoords, true);
            em.EventBus.RaiseLocalEvent(aura, repeated);
            Assert.That(repeated.Handled, Is.True);
            Assert.Multiple(() =>
            {
                Assert.That(em.HasComponent<StandingStateComponent>(target), Is.True, "Target can lie down");
                Assert.That(em.HasComponent<KnockedDownComponent>(target), Is.True, "Knockdown effect");
                Assert.That(em.HasComponent<MutedComponent>(target), Is.True, "Mute effect");
                Assert.That(em.HasComponent<BloodCultCombatMarkComponent>(target), Is.True, "Combat mark effect");
            });
            var dagger = em.SpawnEntity("BloodCultRitualDagger", map.GridCoords);
            var ordinary = em.SpawnEntity("RitualDagger", map.GridCoords);
            em.EventBus.RaiseLocalEvent(target, new AttackedEvent(ordinary, member, map.GridCoords));
            Assert.That(em.GetComponent<BloodCultCombatMarkComponent>(target).Consumed, Is.False);
            em.EventBus.RaiseLocalEvent(target, new AttackedEvent(dagger, member, map.GridCoords));
            Assert.That(em.GetComponent<BloodCultCombatMarkComponent>(target).Consumed, Is.True);
        });
        await pair.RunTicksSync(3);
        await server.WaitAssertion(() =>
        {
            Assert.That(em.EntityExists(aura), Is.False);
            Assert.That(em.HasComponent<BloodCultCombatMarkComponent>(target), Is.False);
            Assert.That(em.HasComponent<StunnedComponent>(target), Is.True);
            var action = actions.AddAction(member, "ActionBloodCultShadowShackles", container: minds.GetMind(member)!.Value)!.Value;
            var count = charges.GetCurrentCharges(action);
            Assert.That(count, Is.GreaterThan(0));
            Assert.That(actions.TryPerformAction(member, new RequestPerformActionEvent(em.GetNetEntity(action), em.GetNetEntity(target))), Is.True);
            Assert.That(em.GetComponent<CuffableComponent>(target).CuffedHandCount, Is.EqualTo(2));
            Assert.That(charges.GetCurrentCharges(action), Is.EqualTo(count - 1));
        });
        await pair.CleanReturnAsync();
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task CombatMarkCannotTriggerAfterStunOrExpiry(bool stunned)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, InLobby = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var timing = server.ResolveDependency<IGameTiming>();
        EntityUid target = default;

        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var member = em.SpawnEntity("MobHuman", map.GridCoords);
            minds.TransferTo(minds.CreateMind(null, "Combat mark tester"), member);
            Assert.That(rules.Convert(rule, member), Is.True);
            target = em.SpawnEntity("MobHuman", map.GridCoords);
            var dagger = em.SpawnEntity("BloodCultRitualDagger", map.GridCoords);
            var mark = em.EnsureComponent<BloodCultCombatMarkComponent>(target);
            Assert.That(mark.DisappearTime, Is.GreaterThan(timing.CurTime));

            if (stunned)
                Assert.That(server.System<SharedStunSystem>().TryAddStunDuration(target, TimeSpan.FromSeconds(2)), Is.True);
            else
                mark.DisappearTime = timing.CurTime;

            var stamina = em.GetComponent<StaminaComponent>(target);
            var before = stamina.StaminaDamage;
            em.EventBus.RaiseLocalEvent(target, new AttackedEvent(dagger, member, map.GridCoords));
            Assert.That(stamina.StaminaDamage, Is.EqualTo(before),
                "A cleared or expired mark cannot proc while waiting for component cleanup");
        });
        await pair.RunTicksSync(3);
        await server.WaitAssertion(() => Assert.That(em.HasComponent<BloodCultCombatMarkComponent>(target), Is.False));
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task VeilShifterRequiresHeldItemAndConsumesChargeOnlyOnSafeTeleport()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, InLobby = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var hands = server.System<SharedHandsSystem>();
        var charges = server.System<SharedChargesSystem>();
        var maps = server.System<SharedMapSystem>();
        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var member = em.SpawnEntity("MobHuman", map.GridCoords);
            minds.TransferTo(minds.CreateMind(null, "Veil tester"), member);
            Assert.That(rules.Convert(rule, member), Is.True);
            var veil = em.SpawnEntity("VeilShifter", map.GridCoords);
            var initial = charges.GetCurrentCharges(veil);
            var before = em.GetComponent<TransformComponent>(member).Coordinates;
            var invalid = new UseInHandEvent(member);
            em.EventBus.RaiseLocalEvent(veil, invalid);
            Assert.That(invalid.Handled, Is.False);
            Assert.That(charges.GetCurrentCharges(veil), Is.EqualTo(initial));
            Assert.That(hands.TryPickupAnyHand(member, veil), Is.True);
            // Fill a wide area of actual floor, ensuring that the teleport has legal destinations.
            for (var y = -14; y <= 14; y++)
            for (var x = -14; x <= 14; x++)
                maps.SetTile(map.Grid.Owner, map.Grid.Comp, new Vector2i(x, y), map.Tile.Tile);
            var soundsBefore = CountVeilSounds();
            em.EnsureComponent<BlockTeleportComponent>(member);
            var blocked = new UseInHandEvent(member);
            em.EventBus.RaiseLocalEvent(veil, blocked);
            Assert.That(blocked.Handled, Is.False);
            Assert.That(CountVeilSounds(), Is.EqualTo(soundsBefore),
                "A canceled teleport must not play departure or arrival sounds");
            Assert.That(charges.GetCurrentCharges(veil), Is.EqualTo(initial));
            Assert.That(em.GetComponent<TransformComponent>(member).Coordinates, Is.EqualTo(before));
            em.RemoveComponent<BlockTeleportComponent>(member);
            var use = new UseInHandEvent(member);
            em.EventBus.RaiseLocalEvent(veil, use);
            Assert.That(use.Handled, Is.True);
            Assert.That(charges.GetCurrentCharges(veil), Is.EqualTo(initial - 1));
            Assert.That(em.GetComponent<TransformComponent>(member).Coordinates, Is.Not.EqualTo(before));
            Assert.That(CountVeilSounds(), Is.EqualTo(soundsBefore + 2));

            int CountVeilSounds() => em.EntityQuery<AudioComponent>().Select(audio => audio.FileName).Count(file =>
                file.EndsWith("/veilin.ogg", StringComparison.Ordinal) ||
                file.EndsWith("/veilout.ogg", StringComparison.Ordinal));
        });
        await pair.CleanReturnAsync();
    }
}
