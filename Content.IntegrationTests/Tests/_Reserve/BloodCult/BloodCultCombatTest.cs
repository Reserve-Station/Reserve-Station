// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Numerics;
using Content.Goobstation.Common.Physics;
using Content.Goobstation.Shared._Reserve.BloodCult.BloodBoilProjectile;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes;
using Content.Shared.Mobs;
using Content.Shared.Projectiles;
using Content.Shared.Mobs.Systems;
using Robust.Shared.Localization;
using Robust.Shared.Maths;
using Content.Shared.Timing;
using Content.Shared.Tag;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.BloodRites;
using Content.Goobstation.Shared._Reserve.BloodCult.Spells;
using Content.Goobstation.Shared._Reserve.BloodCult.UI;
using Content.Server._Reserve.BloodCult.Gamerule;
using Content.Shared.Actions;
using Content.Shared.FixedPoint;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Mind;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.BloodCult;

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodCultCombatTest
{
    private static readonly EntProtoId Human = "MobHuman";
    private static readonly EntProtoId Orb = "BloodOrb";

    [Test]
    public async Task BloodBoilSparesCultistsAndTargetsNonCultists()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, DummyTicker = true, InLobby = false,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var cult = server.System<BloodCultSystem>();
        var runes = server.System<CultRuneSystem>();
        var sessions = await server.AddBloodCultTestPlayers(4);
        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var rivalRule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var maps = server.System<SharedMapSystem>();
            for (var x = 0; x <= 5; x++)
                maps.SetTile(map.Grid.Owner, map.Grid.Comp, new Vector2i(x, 0), map.Tile.Tile);

            var user = SpawnMember(0, rule, map.GridCoords);
            SpawnMember(1, rule, map.GridCoords);
            SpawnMember(2, rule, map.GridCoords);
            SpawnMember(3, rivalRule, map.GridCoords.Offset(new Vector2(4, 0)));
            var rune = SpawnRune();
            Assert.That(runes.InvokeRune((rune, em.GetComponent<CultRuneComponent>(rune)), user),
                Is.EqualTo(Loc.GetString("cult-blood-boil-rune-no-targets")));
            Assert.That(em.EntityQueryEnumerator<BloodBoilProjectileComponent>().MoveNext(out _, out _), Is.False);
            em.DeleteEntity(rune);

            var corpse = em.SpawnEntity(Human, map.GridCoords.Offset(new Vector2(2, 0)));
            server.System<MobStateSystem>().ChangeMobState(corpse, MobState.Dead);
            rune = SpawnRune();
            Assert.That(runes.InvokeRune((rune, em.GetComponent<CultRuneComponent>(rune)), user), Is.Null);

            var shotCount = 0;
            var projectiles = em.EntityQueryEnumerator<BloodBoilProjectileComponent>();
            while (projectiles.MoveNext(out _, out var projectile))
            {
                Assert.That(projectile.Target, Is.EqualTo(corpse));
                shotCount++;
            }
            Assert.That(shotCount, Is.EqualTo(3));

            EntityUid SpawnRune()
            {
                var spawned = em.SpawnEntity("CultRuneBloodBoil", map.GridCoords);
                cult.SetCultRule(spawned, rule);
                return spawned;
            }

            EntityUid SpawnMember(int index, EntityUid faction, EntityCoordinates coordinates)
            {
                var mob = em.SpawnEntity(Human, coordinates);
                minds.TransferTo(minds.CreateMind(sessions[index].UserId, "Blood boil tester"), mob);
                Assert.That(rules.Convert(faction, mob), Is.True);
                return mob;
            }
        });
        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task BloodRitesTransfersBloodAndRejectsForeignActor()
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
        var hands = server.System<SharedHandsSystem>();
        var sessions = await server.AddBloodCultTestPlayers(2);

        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var member = em.SpawnEntity(Human, map.GridCoords);
            var outsider = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.CreateMind(sessions[0].UserId, "Blood rites tester"), member);
            minds.TransferTo(minds.CreateMind(sessions[1].UserId, "Outsider"), outsider);
            Assert.That(rules.Convert(rule, member), Is.True);

            var aura = em.SpawnEntity("BloodRitesAura", map.GridCoords);
            var orb = em.SpawnEntity(Orb, map.GridCoords);
            var source = em.GetComponent<BloodOrbComponent>(orb);
            source.StoredBlood = FixedPoint2.New(100);
            var rites = em.GetComponent<BloodRitesAuraComponent>(aura);
            Assert.That(hands.TryPickupAnyHand(member, aura), Is.True);

            em.EventBus.RaiseLocalEvent(aura, new AfterInteractEvent(outsider, aura, orb, map.GridCoords, true));
            Assert.That(rites.StoredBlood, Is.EqualTo(FixedPoint2.Zero));
            Assert.That(source.StoredBlood, Is.EqualTo(FixedPoint2.New(100)));

            var inanimate = em.SpawnEntity(null, map.GridCoords);
            em.EventBus.RaiseLocalEvent(aura, new AfterInteractEvent(member, aura, inanimate, map.GridCoords, true));
            Assert.That(server.System<UseDelaySystem>().IsDelayed(aura), Is.False);
            var emptyOrb = em.SpawnEntity(Orb, map.GridCoords);
            var empty = new AfterInteractEvent(member, aura, emptyOrb, map.GridCoords, true);
            em.EventBus.RaiseLocalEvent(aura, empty);
            Assert.That(rites.StoredBlood, Is.EqualTo(FixedPoint2.Zero));
            Assert.That(empty.Handled, Is.False);
            Assert.That(server.System<UseDelaySystem>().IsDelayed(aura), Is.False);
            em.EventBus.RaiseLocalEvent(aura, new AfterInteractEvent(member, aura, orb, map.GridCoords, true));
            Assert.That(rites.StoredBlood, Is.EqualTo(FixedPoint2.New(50)));
            Assert.That(source.StoredBlood, Is.EqualTo(FixedPoint2.New(50)));
            em.EventBus.RaiseLocalEvent(aura, new BloodRitesMessage(Orb) { Actor = outsider, UiKey = BloodRitesUiKey.Key });
            Assert.That(rites.StoredBlood, Is.EqualTo(FixedPoint2.New(50)));
            Assert.That(em.EntityExists(aura), Is.True);

            em.EventBus.RaiseLocalEvent(aura, new BloodRitesMessage("BloodSpear") { Actor = member, UiKey = BloodRitesUiKey.Key });
            Assert.That(rites.StoredBlood, Is.EqualTo(FixedPoint2.New(50)));
            Assert.That(em.EntityExists(aura), Is.True);

            em.EventBus.RaiseLocalEvent(aura, new BloodRitesMessage(Orb) { Actor = member, UiKey = BloodRitesUiKey.Key });
            Assert.That(em.EntityExists(aura), Is.False);
            var crafted = hands.EnumerateHeld(member).Single(uid => em.HasComponent<BloodOrbComponent>(uid));
            Assert.That(crafted, Is.Not.EqualTo(orb));
            Assert.That(em.GetComponent<BloodOrbComponent>(crafted).StoredBlood, Is.EqualTo(FixedPoint2.New(50)));
        });

        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task InterruptedBloodExtractionClearsBeamAndAllowsRetry(bool instantRetry)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, DummyTicker = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var hands = server.System<SharedHandsSystem>();
        var transform = server.System<SharedTransformSystem>();
        EntityUid caster = default, victim = default, aura = default;
        BloodRitesAuraComponent rites = default!;

        await server.WaitAssertion(() =>
        {
            caster = em.SpawnEntity(Human, map.GridCoords);
            victim = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.CreateMind(null, "Extraction tester"), caster);
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            Assert.That(rules.Convert(rule, caster), Is.True);

            aura = em.SpawnEntity("BloodRitesAura", map.GridCoords);
            rites = em.GetComponent<BloodRitesAuraComponent>(aura);
            Assert.That(hands.TryPickupAnyHand(caster, aura), Is.True);
            server.System<UseDelaySystem>().SetLength(aura, TimeSpan.FromSeconds(0.1));
            StartDrain();
            Assert.That(em.GetComponent<ComplexJointVisualsComponent>(victim).Data.ContainsKey(em.GetNetEntity(aura)), Is.True);
            transform.SetCoordinates(caster, map.GridCoords.Offset(new Vector2(6, 0)));
        });

        await pair.RunTicksSync(15);
        await server.WaitAssertion(() =>
        {
            Assert.That(rites.Extracting, Is.False);
            Assert.That(rites.StoredBlood, Is.EqualTo(FixedPoint2.Zero));
            Assert.That(em.GetComponent<ComplexJointVisualsComponent>(victim).Data.ContainsKey(em.GetNetEntity(aura)), Is.False);
            transform.SetCoordinates(caster, map.GridCoords);
            if (instantRetry)
            {
                var instantDoAfter = new ProtoId<TagPrototype>("InstantDoAfters");
                server.System<TagSystem>().AddTag(caster, instantDoAfter);
                var retry = new AfterInteractEvent(caster, aura, victim, map.GridCoords, true);
                em.EventBus.RaiseLocalEvent(aura, retry);
                Assert.That(retry.Handled, Is.True);
                Assert.That(rites.Extracting, Is.False);
                Assert.That(rites.StoredBlood, Is.EqualTo(FixedPoint2.New(50)));
                Assert.That(em.GetComponent<ComplexJointVisualsComponent>(victim).Data.ContainsKey(em.GetNetEntity(aura)), Is.False);
            }
            else
                StartDrain();
        });

        await pair.RunTicksSync(75);
        await server.WaitAssertion(() =>
        {
            Assert.That(rites.Extracting, Is.False);
            Assert.That(rites.StoredBlood, Is.EqualTo(FixedPoint2.New(50)));
        });

        await pair.CleanReturnAsync();

        void StartDrain()
        {
            em.EventBus.RaiseLocalEvent(aura, new AfterInteractEvent(caster, aura, victim, map.GridCoords, true));
            Assert.That(rites.Extracting, Is.True);
        }
    }

    [Test]
    public async Task PreparedDaggerSpellIsConsumedAfterCasting()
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
        var hands = server.System<SharedHandsSystem>();
        var actions = server.System<SharedActionsSystem>();
        var sessions = await server.AddBloodCultTestPlayers(1);
        EntityUid member = default;
        BloodCultSpellsComponent spells = default!;

        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            member = em.SpawnEntity(Human, map.GridCoords);
            var mind = minds.CreateMind(sessions[0].UserId, "Spell casting tester");
            minds.TransferTo(mind, member);
            Assert.That(rules.Convert(rule, member), Is.True);
            spells = em.GetComponent<BloodCultSpellsComponent>(mind);
            spells.SpellCreationTime = TimeSpan.FromSeconds(0.1);
            var index = spells.AvailableActions.FindIndex(id => id.Id == "ActionBloodCultSummonRitualDagger");
            Assert.That(index, Is.GreaterThanOrEqualTo(0));
            em.EventBus.RaiseLocalEvent(mind, new CultSpellSelectedMessage(index)
            {
                Actor = member,
                UiKey = CultSpellsUiKey.Key,
            }, true);
        });
        await pair.RunTicksSync(15);
        await server.WaitAssertion(() =>
        {
            Assert.That(spells.ActiveSpells, Has.Count.EqualTo(1));
            var action = spells.ActiveSpells.Single();
            Assert.That(actions.TryPerformAction(member, new RequestPerformActionEvent(em.GetNetEntity(action))), Is.True);
            Assert.That(hands.EnumerateHeld(member).Any(uid =>
                em.GetComponent<MetaDataComponent>(uid).EntityPrototype?.ID == "BloodCultRitualDagger"), Is.True);
        });
        await pair.RunTicksSync(3);
        await server.WaitAssertion(() =>
        {
            Assert.That(spells.ActiveSpells, Is.Empty);
        });

        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();
    }
}
