// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Numerics;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.BloodRites;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult.Items;
using Content.Server.RoundEnd;
using Content.Shared.Body.Systems;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.FixedPoint;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Systems;
using Content.Goobstation.Shared._Reserve.BloodCult.Constructs.SoulShard;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes;
using Content.Server._Reserve.BloodCult.Gamerule;
using Content.Shared.Actions;
using Content.Shared.Mind;
using Content.Shared.Standing;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Reserve.BloodCult;

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodCultConstructActionsTest
{
    [TestCase("ConstructArtificer", "ActionArtificerSummonReviveRune", "CultRuneRevive", false)]
    [TestCase("ConstructArtificer", "ActionArtificerSummonCultWall", "WallCult", false)]
    [TestCase("ConstructArtificer", "ActionArtificerGreaterConjuration", "ConstructShell", false)]
    [TestCase("ConstructArtificer", "ActionArtificerSummonSoulstone", "SoulShard", false)]
    [TestCase("ConstructArtificer", "ActionArtificerLesserMagicMissile", "ProjectileMagicMissile", true)]
    [TestCase("ConstructWraith", "ActionWraithSummonTeleportRune", "CultRuneTeleport", false)]
    [TestCase("ConstructJuggernaut", "ActionJuggernautShield", "WallForceCult", false)]
    [TestCase("ConstructJuggernaut", "ActionJuggernautGauntletEcho", "ProjectileGauntletEcho", true)]
    public async Task ConstructGrantedActionCreatesIntendedEntity(string constructId, string actionId, string result, bool worldTarget)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true, InLobby = true });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var actions = server.System<SharedActionsSystem>();
        var cult = server.System<BloodCultSystem>();
        var maps = server.System<SharedMapSystem>();
        await server.WaitAssertion(() =>
        {
            for (var x = -4; x <= 4; x++)
                for (var y = -4; y <= 4; y++)
                    maps.SetTile(map.Grid.Owner, map.Grid.Comp, new Vector2i(x, y), map.Tile.Tile);
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var construct = em.SpawnEntity(constructId, map.GridCoords);
            minds.TransferTo(minds.GetOrCreateMind(pair.Player!.UserId), construct);
            Assert.That(rules.Convert(rule, construct, construct: true), Is.True);
            var action = actions.GetActions(construct).Single(a => em.GetComponent<MetaDataComponent>(a.Owner).EntityPrototype?.ID == actionId);
            actions.ClearCooldown(action.Owner);
            var before = em.EntityQuery<MetaDataComponent>().Count(x => x.EntityPrototype?.ID == result);
            var request = worldTarget
                ? new RequestPerformActionEvent(em.GetNetEntity(action.Owner), em.GetNetCoordinates(map.GridCoords.Offset(new Vector2(3, 0))))
                : new RequestPerformActionEvent(em.GetNetEntity(action.Owner));
            Assert.That(actions.TryPerformAction(construct, request), Is.True);
            var created = em.EntityQuery<MetaDataComponent>().Where(x => x.EntityPrototype?.ID == result).ToList();
            Assert.That(created.Count, Is.GreaterThan(before), $"{actionId} must produce {result}.");
            foreach (var e in created)
            {
                if (em.HasComponent<CultRuneComponent>(e.Owner))
                    Assert.That(cult.GetRule(e.Owner)?.Owner, Is.EqualTo(rule));
                if (em.TryGetComponent<SoulShardComponent>(e.Owner, out var shard))
                    Assert.That(shard.CultRule, Is.EqualTo(rule));
            }
            // Every listed action already has a configured cooldown.
            Assert.That(actions.TryPerformAction(construct, request), Is.False);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task BlockedConstructRuneDoesNotSpendCooldown()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true, InLobby = true });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var actions = server.System<SharedActionsSystem>();
        var maps = server.System<SharedMapSystem>();
        await server.WaitAssertion(() =>
        {
            for (var x = -4; x <= 4; x++)
                for (var y = -4; y <= 4; y++)
                    maps.SetTile(map.Grid.Owner, map.Grid.Comp, new Vector2i(x, y), map.Tile.Tile);
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var construct = em.SpawnEntity("ConstructJuggernaut", map.GridCoords);
            minds.TransferTo(minds.GetOrCreateMind(pair.Player!.UserId), construct);
            Assert.That(server.System<BloodCultRuleSystem>().Convert(rule, construct, construct: true), Is.True);
            var action = actions.GetActions(construct).Single(a => em.GetComponent<MetaDataComponent>(a.Owner).EntityPrototype?.ID == "ActionJuggernautSummonBarrierRune");
            actions.ClearCooldown(action.Owner);
            var large = em.SpawnEntity("CultRuneUnfinishedLarge", map.GridCoords.Offset(new Vector2(1, 0)));
            var request = new RequestPerformActionEvent(em.GetNetEntity(action.Owner));

            actions.TryPerformAction(construct, request);
            Assert.That(Barriers(), Is.Zero);
            Assert.That(actions.IsCooldownActive(action.Comp), Is.False);

            em.DeleteEntity(large);
            actions.TryPerformAction(construct, request);
            Assert.That(Barriers(), Is.EqualTo(1));
            Assert.That(actions.IsCooldownActive(action.Comp), Is.True);
        });
        await pair.CleanReturnAsync();

        int Barriers() => em.EntityQuery<MetaDataComponent>().Count(x => x.EntityPrototype?.ID == "CultRuneBarrier");
    }

    [Test]
    public async Task ArtificerConvertsExistingFloor()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true, InLobby = true });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var actions = server.System<SharedActionsSystem>();
        await server.WaitAssertion(() =>
        {
            var construct = em.SpawnEntity("ConstructArtificer", map.GridCoords);
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var minds = server.System<SharedMindSystem>();
            minds.TransferTo(minds.GetOrCreateMind(pair.Player!.UserId), construct);
            Assert.That(server.System<BloodCultRuleSystem>().Convert(rule, construct, construct: true), Is.True);
            var action = actions.GetActions(construct).Single(a => em.GetComponent<MetaDataComponent>(a.Owner).EntityPrototype?.ID == "ActionArtificerSummonCultFloor");
            actions.ClearCooldown(action.Owner);
            var tile = server.ResolveDependency<ITileDefinitionManager>()["CultFloor"];
            var maps = server.System<SharedMapSystem>();
            Assert.That(maps.GetTileRef(map.Grid, map.GridCoords).Tile.TypeId, Is.Not.EqualTo(tile.TileId));
            Assert.That(actions.TryPerformAction(construct, new RequestPerformActionEvent(em.GetNetEntity(action.Owner))), Is.True);
            Assert.That(maps.GetTileRef(map.Grid, map.GridCoords).Tile.TypeId, Is.EqualTo(tile.TileId));
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task WraithJauntReturnsMindAndCultActions()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true, InLobby = true });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var actions = server.System<SharedActionsSystem>();
        var cult = server.System<BloodCultSystem>();
        EntityUid construct = default, rule = default, mind = default, jaunt = default;
        await server.WaitAssertion(() =>
        {
            rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            construct = em.SpawnEntity("ConstructWraith", map.GridCoords);
            mind = minds.GetOrCreateMind(pair.Player!.UserId);
            minds.TransferTo(mind, construct);
            Assert.That(rules.Convert(rule, construct, construct: true), Is.True);
            var action = actions.GetActions(construct).Single(a => em.GetComponent<MetaDataComponent>(a.Owner).EntityPrototype?.ID == "ActionWraithJaunt");
            Assert.That(actions.TryPerformAction(construct, new RequestPerformActionEvent(em.GetNetEntity(action.Owner))), Is.True);
            jaunt = pair.Player.AttachedEntity!.Value;
            Assert.That(jaunt, Is.Not.EqualTo(construct));
            Assert.That(em.GetComponent<MetaDataComponent>(jaunt).EntityPrototype?.ID, Is.EqualTo("WraithJaunt"));
            Assert.That(cult.GetRule(jaunt)?.Owner, Is.EqualTo(rule));
        });
        await pair.RunTicksSync(240);
        await server.WaitAssertion(() =>
        {
            Assert.That(pair.Player!.AttachedEntity, Is.EqualTo(construct));
            Assert.That(minds.GetMind(construct), Is.EqualTo(mind));
            Assert.That(cult.GetRule(construct)?.Owner, Is.EqualTo(rule));
            Assert.That(actions.GetActions(construct).Any(a => em.GetComponent<MetaDataComponent>(a.Owner).EntityPrototype?.ID == "ActionWraithSummonTeleportRune"), Is.True);
            Assert.That(em.EntityExists(jaunt), Is.False);
        });
        await pair.CleanReturnAsync();
    }
}

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodCultItemsAuditTest
{
    [TestCase("BloodBoltBarrage", true, true)]
    [TestCase("BloodBoltBarrage", false, false)]
    [TestCase("ArcaneBarrage", false, true)]
    public async Task BloodBoltBarrageCanOnlyBeFiredByCultist(string prototype, bool cultist, bool shouldShoot)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true, InLobby = true });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var hands = server.System<SharedHandsSystem>();
        var guns = server.System<SharedGunSystem>();
        EntityUid user = default, gun = default;
        await server.WaitAssertion(() =>
        {
            user = em.SpawnEntity("MobHuman", map.GridCoords);
            minds.TransferTo(minds.GetOrCreateMind(pair.Player!.UserId), user);
            if (cultist)
            {
                var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
                Assert.That(server.System<BloodCultRuleSystem>().Convert(rule, user), Is.True);
            }
            gun = em.SpawnEntity(prototype, map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(user, gun), Is.True);
        });
        await pair.RunTicksSync(20);
        await server.WaitAssertion(() =>
        {
            var ammo = em.GetComponent<BasicEntityAmmoProviderComponent>(gun);
            var before = ammo.Count;
            Assert.That(before, Is.GreaterThan(0));
            var shot = guns.AttemptShoot(user, (gun, em.GetComponent<GunComponent>(gun)), map.GridCoords.Offset(new Vector2(3, 0)));
            Assert.That(shot, Is.EqualTo(shouldShoot), "CultItem must reject a non-cultist shooter without changing ordinary guns.");
            Assert.That(ammo.Count, Is.EqualTo(before - (shouldShoot ? 1 : 0)));
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task BloodBoltBarrageStaysInHandWhenStunned()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var hands = server.System<SharedHandsSystem>();
        await server.WaitAssertion(() =>
        {
            var user = em.SpawnEntity("MobHuman", map.GridCoords);
            var barrage = em.SpawnEntity("BloodBoltBarrage", map.GridCoords);
            var crowbar = em.SpawnEntity("Crowbar", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(user, barrage), Is.True);
            Assert.That(hands.TryPickupAnyHand(user, crowbar), Is.True);
            var ev = new DropHandItemsEvent();
            em.EventBus.RaiseLocalEvent(user, ref ev);
            Assert.That(hands.IsHolding(user, crowbar), Is.False);
            Assert.That(hands.IsHolding(user, barrage), Is.True);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ShuttleCurseConsumesOnlySuccessfulDelaysAndHonorsCharges()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true, DummyTicker = false, InLobby = false });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var hands = server.System<SharedHandsSystem>();
        var interaction = server.System<SharedInteractionSystem>();
        var roundEnd = server.System<RoundEndSystem>();
        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var state = em.GetComponent<BloodCultRuleComponent>(rule);
            var user = em.SpawnEntity("MobHuman", map.GridCoords);
            minds.TransferTo(minds.GetOrCreateMind(pair.Player!.UserId), user);
            Assert.That(rules.Convert(rule, user), Is.True);
            var remaining = state.ShuttleDelays;
            var orb = em.SpawnEntity("ShuttleCurse", map.GridCoords);
            var delay = em.GetComponent<ShuttleCurseComponent>(orb).DelayTime;
            Assert.That(hands.TryPickupAnyHand(user, orb), Is.True);
            Assert.That(roundEnd.ExpectedCountdownEnd, Is.Null);
            interaction.UseInHandInteraction(user, orb);
            Assert.That(em.EntityExists(orb), Is.True);
            Assert.That(state.ShuttleDelays, Is.EqualTo(remaining));
            roundEnd.RequestRoundEnd(TimeSpan.FromMinutes(10), checkCooldown: false);
            var end = roundEnd.ExpectedCountdownEnd;
            Assert.That(end, Is.Not.Null);
            for (var i = 0; i < remaining; i++)
            {
                if (i != 0)
                {
                    orb = em.SpawnEntity("ShuttleCurse", map.GridCoords);
                    Assert.That(hands.TryPickupAnyHand(user, orb), Is.True);
                }
                interaction.UseInHandInteraction(user, orb);
                Assert.That(em.EntityExists(orb), Is.False);
                Assert.That(state.ShuttleDelays, Is.EqualTo(remaining - i - 1));
                Assert.That(roundEnd.ExpectedCountdownEnd, Is.EqualTo(end + delay * (i + 1)));
            }
            var overLimit = em.SpawnEntity("ShuttleCurse", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(user, overLimit), Is.True);
            interaction.UseInHandInteraction(user, overLimit);
            Assert.That(em.EntityExists(overLimit), Is.True);
            Assert.That(roundEnd.ExpectedCountdownEnd, Is.EqualTo(end + delay * remaining));
            roundEnd.CancelRoundEndCountdown(forceRecall: true);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task BloodRitesActuallyRestoresBloodAndHealsAllyButNotEnemy()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true, InLobby = true });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var hands = server.System<SharedHandsSystem>();
        var damage = server.System<DamageableSystem>();
        var blood = server.System<SharedBloodstreamSystem>();
        var interaction = server.System<SharedInteractionSystem>();
        EntityUid user = default, ally = default, enemy = default, aura = default;
        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var rival = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            user = em.SpawnEntity("MobHuman", map.GridCoords);
            ally = em.SpawnEntity("MobHuman", map.GridCoords);
            enemy = em.SpawnEntity("MobHuman", map.GridCoords);
            minds.TransferTo(minds.GetOrCreateMind(pair.Player!.UserId), user);
            minds.TransferTo(minds.CreateMind(null, "Ally"), ally);
            minds.TransferTo(minds.CreateMind(null, "Rival"), enemy);
            Assert.That(rules.Convert(rule, user), Is.True);
            Assert.That(rules.Convert(rule, ally), Is.True);
            Assert.That(rules.Convert(rival, enemy), Is.True);
            aura = em.SpawnEntity("BloodRitesAura", map.GridCoords);
            var orb = em.SpawnEntity("BloodOrb", map.GridCoords);
            em.GetComponent<BloodOrbComponent>(orb).StoredBlood = FixedPoint2.New(50);
            Assert.That(hands.TryPickupAnyHand(user, aura), Is.True);
            interaction.UserInteraction(user, map.GridCoords, orb);
            Assert.That(em.GetComponent<BloodRitesAuraComponent>(aura).StoredBlood, Is.EqualTo(FixedPoint2.New(50)));
        });
        await pair.RunTicksSync(20);
        await server.WaitAssertion(() =>
        {
            var blunt = new DamageSpecifier { DamageDict = new() { ["Blunt"] = 10 } };
            foreach (var target in new[] { ally, enemy })
            {
                Assert.That(damage.TryChangeDamage(target, blunt, ignoreResistances: true, targetPart: TargetBodyPart.Chest), Is.True);
                Assert.That(blood.TryModifyBloodLevel(target, -20), Is.True);
            }
            var stored = em.GetComponent<BloodRitesAuraComponent>(aura);
            var damageBefore = damage.GetDamage((enemy, em.GetComponent<Content.Shared.Damage.Components.DamageableComponent>(enemy))).GetTotal();
            var bloodBefore = blood.GetBloodLevel(enemy);
            interaction.UserInteraction(user, map.GridCoords, enemy);
            Assert.That(stored.StoredBlood, Is.EqualTo(FixedPoint2.New(50)));
            Assert.That(damage.GetDamage((enemy, em.GetComponent<Content.Shared.Damage.Components.DamageableComponent>(enemy))).GetTotal(), Is.EqualTo(damageBefore));
            Assert.That(blood.GetBloodLevel(enemy), Is.EqualTo(bloodBefore));
            var allyDamage = damage.GetDamage((ally, em.GetComponent<Content.Shared.Damage.Components.DamageableComponent>(ally))).GetTotal();
            var allyBlood = blood.GetBloodLevel(ally);
            interaction.UserInteraction(user, map.GridCoords, ally);
            Assert.That(damage.GetDamage((ally, em.GetComponent<Content.Shared.Damage.Components.DamageableComponent>(ally))).GetTotal(), Is.LessThan(allyDamage));
            Assert.That(blood.GetBloodLevel(ally), Is.GreaterThan(allyBlood));
            Assert.That(stored.StoredBlood, Is.LessThan(FixedPoint2.New(50)));
            Assert.That(stored.StoredBlood, Is.GreaterThanOrEqualTo(FixedPoint2.Zero));
        });
        await pair.CleanReturnAsync();
    }
}
