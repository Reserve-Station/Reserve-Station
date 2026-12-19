// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using System.Linq;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.Constructs;
using Content.Goobstation.Shared._Reserve.BloodCult.Constructs.SoulShard;
using Content.Goobstation.Shared._Reserve.BloodCult.Deconvert;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes.Revive;
using Content.Goobstation.Shared._Reserve.BloodCult.Spells;
using Content.Goobstation.Shared.Religion;
using Content.Goobstation.Common.Religion;
using Content.Server._Reserve.BloodCult.Gamerule;
using Content.Shared._White.RadialSelector;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Actions.Components;
using Content.Shared.Stacks;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Mind;
using Content.Shared.Interaction;
using Content.Shared.NPC.Systems;
using Content.Shared._Starlight.CollectiveMind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._Reserve.BloodCult;

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodCultLifecycleTest
{
    private static readonly EntProtoId Human = "MobHuman";
    private static readonly ProtoId<BloodRunePrototype> ReviveRune = "CultRuneRevive";

    private static PoolSettings Settings(bool liveTicker = false) => new()
    {
        Connected = true,
        Dirty = true,
        DummyTicker = !liveTicker,
        InLobby = liveTicker,
    };

    [Test]
    public async Task ReviveConsumesChargesOnlyForOwnCult()
    {
        await using var pair = await PoolManager.GetServerClient(Settings());
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var runes = server.System<CultRuneSystem>();
        var mobs = server.System<MobStateSystem>();
        var sessions = await server.AddBloodCultTestPlayers(3);

        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var otherRule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var state = em.GetComponent<BloodCultRuleComponent>(rule);
            var invoker = Spawn(sessions[0], rule);
            var own = Spawn(sessions[1], rule);
            var other = Spawn(sessions[2], otherRule);
            var rune = runes.TrySpawnRune(invoker, map.GridCoords, ReviveRune)!.Value;
            var ent = (rune, em.GetComponent<CultRuneComponent>(rune));
            var cost = em.GetComponent<CultRuneReviveComponent>(rune).ChargesUsed;
            var charges = state.ReviveCharges;

            mobs.ChangeMobState(other, MobState.Dead);
            Assert.That(runes.InvokeRune(ent, invoker), Is.Not.Null);
            Assert.That(state.ReviveCharges, Is.EqualTo(charges));
            Assert.That(mobs.IsDead(other), Is.True);
            mobs.ChangeMobState(own, MobState.Dead);
            rune = runes.TrySpawnRune(invoker, map.GridCoords, ReviveRune)!.Value;
            ent = (rune, em.GetComponent<CultRuneComponent>(rune));
            ent.Item2.ActivationDamage = new DamageSpecifier { DamageDict = { ["Slash"] = 5 } };
            Assert.That(runes.InvokeRune(ent, invoker), Is.Null);
            Assert.That(mobs.IsAlive(own), Is.True);
            Assert.That(em.GetComponent<DamageableComponent>(invoker).TotalDamage > 0, Is.True,
                "The revival target lookup must not overwrite the original invokers");
            Assert.That(em.GetComponent<DamageableComponent>(own).TotalDamage == 0, Is.True);
            Assert.That(mobs.IsDead(other), Is.True);
            Assert.That(state.ReviveCharges, Is.EqualTo(charges - cost));
        });

        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();

        EntityUid Spawn(ICommonSession session, EntityUid rule)
        {
            var mob = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.CreateMind(session.UserId, "Revival tester"), mob);
            Assert.That(rules.Convert(rule, mob), Is.True);
            return mob;
        }
    }

    [Test]
    public async Task SoulShardCanChooseOnlyItsOwnConstruct()
    {
        await using var pair = await PoolManager.GetServerClient(Settings());
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var cult = server.System<BloodCultSystem>();
        var shards = server.System<SoulShardSystem>();
        var slots = server.System<ItemSlotsSystem>();
        var sessions = await server.AddBloodCultTestPlayers(2);

        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var state = em.GetComponent<BloodCultRuleComponent>(rule);
            var shard = shards.SpawnShard(map.GridCoords, rule);
            var mind = minds.CreateMind(sessions[0].UserId, "Construct tester");
            minds.TransferTo(mind, shard);
            Assert.That(cult.IsCultist(shard), Is.True);
            var outsider = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.CreateMind(sessions[1].UserId, "Outsider"), outsider);
            var shell = em.SpawnEntity("ConstructShell", map.GridCoords);
            Assert.That(slots.TryInsert(shell, "Shard", shard, outsider), Is.True);

            var forged = new RadialSelectorSelectedMessage("ConstructJuggernaut")
            {
                Actor = outsider,
                UiKey = RadialSelectorUiKey.Key,
            };
            em.EventBus.RaiseLocalEvent(shell, forged, true);
            Assert.That(sessions[0].AttachedEntity, Is.EqualTo(shard));

            var wrongType = new RadialSelectorSelectedMessage("ConstructJuggernautHoly")
            {
                Actor = shard,
                UiKey = RadialSelectorUiKey.Key,
            };
            em.EventBus.RaiseLocalEvent(shell, wrongType, true);
            Assert.That(sessions[0].AttachedEntity, Is.EqualTo(shard));

            var selection = new RadialSelectorSelectedMessage("ConstructJuggernaut")
            {
                Actor = shard,
                UiKey = RadialSelectorUiKey.Key,
            };
            em.EventBus.RaiseLocalEvent(shell, selection, true);
            var construct = sessions[0].AttachedEntity!.Value;
            Assert.That(construct, Is.Not.EqualTo(shard));
            Assert.That(em.GetComponent<MetaDataComponent>(construct).EntityPrototype?.ID, Is.EqualTo("ConstructJuggernaut"));
            Assert.That(em.HasComponent<ConstructComponent>(construct), Is.True);
            Assert.That(cult.IsCultist(construct), Is.True);
            Assert.That(cult.GetRule(construct)?.Owner, Is.EqualTo(rule));
            Assert.That(state.Constructs, Has.Count.EqualTo(1));
            Assert.That(state.Constructs[0], Is.EqualTo(construct));
        });

        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();
    }

    [TestCase("SheetPlasteel", "RunedMetal1")]
    [TestCase("BorgChassisGeneric", "ConstructShell")]
    public async Task TwistedConstructionWorksOnOriginalTargets(string source, string result)
    {
        await using var pair = await PoolManager.GetServerClient(Settings());
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var isBorg = result == "ConstructShell";
        EntityUid target = default;
        EntityUid? borgMind = null;
        int originalCount = 0;

        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var user = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.CreateMind(null, "Ritual tester"), user);
            Assert.That(server.System<BloodCultRuleSystem>().Convert(rule, user), Is.True);
            target = em.SpawnEntity(source, map.GridCoords);
            if (isBorg)
            {
                borgMind = minds.CreateMind(null, "Borg tester");
                minds.TransferTo(borgMind.Value, target);
            }
            else
                originalCount = em.GetComponent<StackComponent>(target).Count;

            var action = em.SpawnEntity("ActionBloodCultTwistedConstruction", MapCoordinates.Nullspace);
            var invocation = new BloodCultTwistedConstructionEvent
            {
                Performer = user,
                Target = target,
                Action = (action, em.GetComponent<ActionComponent>(action)),
            };
            em.EventBus.RaiseLocalEvent(action, invocation, true);
            Assert.That(invocation.Handled, Is.True);
        });
        await pair.RunTicksSync(210);
        await server.WaitAssertion(() =>
        {
            Assert.That(em.EntityExists(target), Is.False);
            var replacements = em.EntityQueryEnumerator<MetaDataComponent>();
            EntityUid? replacement = null;
            while (replacements.MoveNext(out var uid, out var metadata))
            {
                if (metadata.EntityPrototype?.ID != result)
                    continue;
                Assert.That(replacement, Is.Null);
                replacement = uid;
            }

            Assert.That(replacement, Is.Not.Null);
            if (isBorg)
            {
                var shard = server.System<ItemSlotsSystem>().GetItemOrNull(replacement.Value, "Shard");
                Assert.That(shard, Is.Not.Null);
                Assert.That(minds.GetMind(shard.Value), Is.EqualTo(borgMind));
            }
            else
                Assert.That(em.GetComponent<StackComponent>(replacement.Value).Count, Is.EqualTo(originalCount));
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task PurifiedShardAndConstructAreAlignedWithCrew()
    {
        await using var pair = await PoolManager.GetServerClient(Settings());
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var shards = server.System<SoulShardSystem>();
        var factions = server.System<NpcFactionSystem>();

        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var chaplain = em.SpawnEntity(Human, map.GridCoords);
            em.EnsureComponent<BibleUserComponent>(chaplain);
            var bible = em.SpawnEntity("BibleQuaran", map.GridCoords);
            var ordinary = shards.SpawnShard(map.GridCoords, rule);
            minds.TransferTo(minds.CreateMind(null, "Ordinary shard"), ordinary);
            Assert.That(em.GetComponent<CollectiveMindComponent>(ordinary).Channels.Select(x => x.Id),
                Does.Contain("BloodCult"));

            var shard = shards.SpawnShard(map.GridCoords, rule);
            var blessing = new AfterInteractUsingEvent(chaplain, bible, shard, map.GridCoords, true);
            em.EventBus.RaiseLocalEvent(shard, blessing, true);
            Assert.That(blessing.Handled, Is.True);
            Assert.That(em.GetComponent<SoulShardComponent>(shard).IsBlessed, Is.True);
            minds.TransferTo(minds.CreateMind(null, "Purified shard"), shard);
            Assert.That(em.GetComponent<CollectiveMindComponent>(shard).Channels, Is.Empty);

            var cultConstruct = em.SpawnEntity("ConstructJuggernaut", map.GridCoords);
            foreach (var prototype in new[] { "ConstructJuggernautHoly", "ConstructArtificerHoly", "ConstructWraithHoly" })
            {
                var purified = em.SpawnEntity(prototype, map.GridCoords);
                Assert.That(factions.IsEntityFriendly(purified, chaplain), Is.True, prototype);
                Assert.That(factions.IsEntityFriendly(purified, cultConstruct), Is.False, prototype);
            }
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ArtificerRepairsConstructsRegardlessOfTheirSide()
    {
        await using var pair = await PoolManager.GetServerClient(Settings());
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var damage = server.System<DamageableSystem>();

        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var rival = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var artificer = SpawnMember("ConstructArtificer", rule);
            var ally = SpawnMember("ConstructJuggernaut", rule);
            var enemy = SpawnMember("ConstructJuggernaut", rival);
            var holy = em.SpawnEntity("ConstructJuggernautHoly", map.GridCoords);

            CheckStrike(ally);
            CheckStrike(enemy);
            CheckStrike(holy);

            EntityUid SpawnMember(string prototype, EntityUid faction)
            {
                var construct = em.SpawnEntity(prototype, map.GridCoords);
                minds.TransferTo(minds.CreateMind(null, "Construct tester"), construct);
                Assert.That(rules.Convert(faction, construct, construct: true), Is.True);
                return construct;
            }

            void CheckStrike(EntityUid target)
            {
                var blunt = new DamageSpecifier { DamageDict = { ["Blunt"] = 20 } };
                Assert.That(damage.TryChangeDamage(target, blunt, true, false), Is.True);
                var state = em.GetComponent<DamageableComponent>(target);
                var before = state.TotalDamage;
                var hit = new BeforeHarmfulActionEvent(artificer, HarmfulActionType.Harm);
                em.EventBus.RaiseLocalEvent(target, hit);
                Assert.That(hit.Cancelled, Is.True);
                Assert.That(state.TotalDamage, Is.LessThan(before));
            }
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task HolyWaterDeconversionResumesWithTheSameProgressAfterPause()
    {
        await using var pair = await PoolManager.GetServerClient(Settings());
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var cult = server.System<BloodCultSystem>();
        var metadata = server.System<MetaDataSystem>();
        var timing = server.ResolveDependency<IGameTiming>();
        EntityUid member = default;
        TimeSpan remaining = default, elapsed = default, originalEnd = default;

        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            member = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.CreateMind(null, "Pause tester"), member);
            Assert.That(rules.Convert(rule, member), Is.True);

            var cleanse = em.EnsureComponent<BloodCultDeconvertComponent>(member);
            cleanse.DeconversionEndTime = timing.CurTime + TimeSpan.FromSeconds(1);
            cleanse.NextUpdate = timing.CurTime;
            elapsed = timing.CurTime - cleanse.DeconversionStartTime;
            remaining = cleanse.DeconversionEndTime - timing.CurTime;
            originalEnd = cleanse.DeconversionEndTime;
            metadata.SetEntityPaused(member, true);
        });
        await pair.RunTicksSync(120);
        await server.WaitAssertion(() =>
        {
            Assert.That(timing.CurTime, Is.GreaterThan(originalEnd));
            Assert.That(cult.IsCultist(member), Is.True);
            metadata.SetEntityPaused(member, false);

            var cleanse = em.GetComponent<BloodCultDeconvertComponent>(member);
            Assert.That(cleanse.DeconversionEndTime - timing.CurTime, Is.EqualTo(remaining));
            Assert.That(timing.CurTime - cleanse.DeconversionStartTime, Is.EqualTo(elapsed));
        });
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() => Assert.That(cult.IsCultist(member), Is.True,
            "The original deadline elapsed during the pause and must not cleanse the cultist on resume"));
        await pair.RunTicksSync(180);
        await server.WaitAssertion(() =>
        {
            Assert.That(cult.IsCultist(member), Is.False);
            Assert.That(em.HasComponent<BloodCultDeconvertComponent>(member), Is.False);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task SpellPreparationAndDeconversionRemoveCultPowers()
    {
        await using var pair = await PoolManager.GetServerClient(Settings(liveTicker: true));
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var cult = server.System<BloodCultSystem>();
        var sessions = await server.AddBloodCultTestPlayers(2);
        var ui = server.System<SharedUserInterfaceSystem>();
        var transform = server.System<SharedTransformSystem>();
        EntityUid member = default;
        EntityUid mind = default;
        EntityUid spellAction = default;
        EntityUid outsider = default;
        EntityUid rule = default;
        BloodCultSpellsComponent spells = default!;

        await server.WaitAssertion(() =>
        {
            rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            member = em.SpawnEntity(Human, map.GridCoords);
            mind = minds.CreateMind(sessions[0].UserId, "Spell tester");
            minds.TransferTo(mind, member);
            outsider = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.CreateMind(sessions[1].UserId, "Outsider"), outsider);
            Assert.That(rules.Convert(rule, member), Is.True);
            spells = em.GetComponent<BloodCultSpellsComponent>(mind);
            spells.SpellCreationTime = TimeSpan.FromSeconds(0.1);
            SelectSpell(outsider, 0);
        });

        await pair.RunTicksSync(15);
        await server.WaitAssertion(() =>
        {
            Assert.That(spells.ActiveSpells, Is.Empty);
            ui.OpenUi(mind, CultSpellsUiKey.Key, member);
            Assert.That(ui.IsUiOpen(mind, CultSpellsUiKey.Key, member), Is.True);
            SelectSpell(member, 0);
            transform.SetCoordinates(member, map.GridCoords.Offset(new Vector2(6, 0)));
        });
        await pair.RunTicksSync(15);
        await server.WaitAssertion(() =>
        {
            Assert.That(spells.ActiveSpells, Is.Empty, "Moving cancels preparation");
            Assert.That(!em.GetComponent<DamageableComponent>(member).Damage.DamageDict.TryGetValue("Slash", out var slash) || slash == 0, Is.True,
                "A cancelled preparation does not take blood");
            transform.SetCoordinates(member, map.GridCoords);
            SelectSpell(member, 0);
        });
        await pair.RunTicksSync(15);
        await server.WaitAssertion(() =>
        {
            Assert.That(spells.ActiveSpells, Has.Count.EqualTo(1));
            SelectSpell(member, 1);
        });
        await pair.RunTicksSync(15);
        await server.WaitAssertion(() =>
        {
            Assert.That(spells.ActiveSpells, Has.Count.EqualTo(1));
            spellAction = spells.ActiveSpells.Single();
            Assert.That(em.GetComponent<MetaDataComponent>(spellAction).EntityPrototype?.ID,
                Is.EqualTo("ActionBloodCultStun"));
            Assert.That(ui.IsUiOpen(mind, CultSpellsUiKey.Key, member), Is.True);
            var deconvert = em.EnsureComponent<BloodCultDeconvertComponent>(member);
            deconvert.DeconversionEndTime = TimeSpan.Zero;
            deconvert.NextUpdate = TimeSpan.Zero;
        });
        await pair.RunTicksSync(60);
        await server.WaitAssertion(() =>
        {
            Assert.That(cult.IsCultist(member), Is.False);
            Assert.That(cult.GetRule(member), Is.Null);
            Assert.That(em.HasComponent<BloodCultSpellsComponent>(mind), Is.False);
            Assert.That(em.EntityExists(spellAction), Is.False, "Cleansing removes the prepared ability");
            Assert.That(ui.IsUiOpen(mind, CultSpellsUiKey.Key, member), Is.False,
                "Cleansing closes a spell menu that is already open");
            Assert.That(em.HasComponent<BloodCultMemberComponent>(member), Is.False);
            Assert.That(em.HasComponent<WeakToHolyComponent>(member), Is.False);
            Assert.That(em.GetComponent<BloodCultRuleComponent>(rule).Cultists, Is.Empty);
            Assert.That(em.GetComponent<MindComponent>(mind).Objectives, Is.Empty);
        });
        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();

        void SelectSpell(EntityUid actor, int index)
        {
            var message = new CultSpellSelectedMessage(index)
            {
                Actor = actor,
                UiKey = CultSpellsUiKey.Key,
            };
            em.EventBus.RaiseLocalEvent(mind, message, true);
        }
    }
}
