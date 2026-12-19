// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using System.Linq;
using Content.Goobstation.Common.BlockTeleport;
using Content.Goobstation.Shared._Reserve.BloodCult.Deconvert;
using Content.Shared.Actions;
using Content.Shared.Actions.Components;
using Robust.Shared.Maths;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes.Apocalypse;
using Content.Shared.Timing;
using Content.Shared._Goobstation.Wizard.Teleport;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.Constructs.SoulShard;
using Content.Goobstation.Shared._Reserve.BloodCult.Empower;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes.Teleport;
using Content.Goobstation.Shared._Reserve.BloodCult.Spells;
using Content.Server._Reserve.BloodCult.Gamerule;
using Content.Server.GameTicking;
using Content.Server.Station.Systems;
using Content.Shared.Mind;
using Content.Shared.NPC.Systems;
using Content.Shared.Station.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Localization;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.BloodCult;

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodCultRuntimeTest
{
    private static readonly EntProtoId Human = "MobHuman";
    private static readonly EntProtoId TeleportAction = "ActionBloodCultTeleport";
    private static readonly ProtoId<BloodRunePrototype> Offering = "CultRuneOffering";
    private static readonly ProtoId<BloodRunePrototype> Empower = "CultRuneEmpower";

    [TestCase(false)]
    [TestCase(true)]
    public async Task OfferingConvertsOrSacrifices(bool sacrifice)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true,
            Dirty = true,
            DummyTicker = true,
            InLobby = false,
        });
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var cult = server.System<BloodCultSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var runes = server.System<CultRuneSystem>();
        var ticker = server.System<GameTicker>();
        var stations = server.System<StationSystem>();
        var sessions = await server.AddBloodCultTestPlayers(4);

        await server.WaitAssertion(() =>
        {
            var station = entities.SpawnEntity(null, MapCoordinates.Nullspace);
            entities.EnsureComponent<StationDataComponent>(station);
            stations.AddGridToStation(station, map.GridCoords.EntityId);
            var victim = SpawnPlayer(sessions[0], map.GridCoords);
            Assert.That(ticker.StartGameRule("BloodCult", out var rule), Is.True);
            var state = entities.GetComponent<BloodCultRuleComponent>(rule);
            Assert.That(state.OfferingTarget, Is.EqualTo(victim));
            if (!sacrifice)
                server.System<SharedTransformSystem>().SetCoordinates(victim, map.GridCoords.Offset(new Vector2(6, 0)));

            var first = SpawnPlayer(sessions[1], map.GridCoords);
            var second = SpawnPlayer(sessions[2], map.GridCoords);
            var third = SpawnPlayer(sessions[3], map.GridCoords);
            Assert.That(rules.Convert(rule, first), Is.True);
            Assert.That(rules.Convert(rule, second), Is.True);
            if (sacrifice)
                Assert.That(rules.Convert(rule, third), Is.True);

            Assert.That(cult.IsCultist(first), Is.True);
            Assert.That(cult.GetRule(first)?.Owner, Is.EqualTo(rule));
            var firstMind = minds.GetMind(first)!.Value;
            Assert.That(entities.HasComponent<BloodCultSpellsComponent>(firstMind), Is.True);
            Assert.That(entities.GetComponent<MindComponent>(firstMind).Objectives, Has.Count.EqualTo(2));

            var rune = runes.TrySpawnRune(first, map.GridCoords, Offering);
            Assert.That(rune, Is.Not.Null);
            var runeEnt = (rune!.Value, entities.GetComponent<CultRuneComponent>(rune.Value));
            Assert.That(runes.InvokeRune(runeEnt, sacrifice ? victim : third), Is.Not.Null);

            var previousCharges = state.ReviveCharges;
            var target = sacrifice ? victim : third;
            var transform = server.System<SharedTransformSystem>();
            transform.SetCoordinates(target, map.GridCoords.Offset(new Vector2(6, 0)));
            Assert.That(runes.InvokeRune(runeEnt, first), Is.EqualTo(Loc.GetString("cult-rune-no-victims")));
            Assert.That(server.System<UseDelaySystem>().IsDelayed(rune.Value), Is.False);
            Assert.That(state.ReviveCharges, Is.EqualTo(previousCharges));

            transform.SetCoordinates(target, map.GridCoords);
            Assert.That(runes.InvokeRune(runeEnt, first), Is.Null,
                "The group should be able to retry immediately once a valid target is on the rune");
            Assert.That(server.System<UseDelaySystem>().IsDelayed(rune.Value), Is.True);
            if (sacrifice)
            {
                Assert.That(state.TargetSacrificed, Is.True);
                Assert.That(state.OfferingTarget, Is.Null);
                Assert.That(state.ReviveCharges, Is.EqualTo(previousCharges + 1));
                Assert.That(state.Cultists, Has.Count.EqualTo(3));
                Assert.That(sessions[0].AttachedEntity, Is.Not.Null);
                Assert.That(entities.HasComponent<SoulShardComponent>(sessions[0].AttachedEntity!.Value), Is.True);
            }
            else
            {
                Assert.That(cult.IsCultist(third), Is.True);
                Assert.That(state.Cultists, Has.Count.EqualTo(3));
                Assert.That(state.TargetSacrificed, Is.False);
                Assert.That(state.OfferingTarget, Is.EqualTo(victim));
            }
        });
        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();

        EntityUid SpawnPlayer(ICommonSession session, EntityCoordinates coordinates)
        {
            var mob = entities.SpawnEntity(Human, coordinates);
            var mind = minds.CreateMind(session.UserId, "Cult runtime tester");
            minds.TransferTo(mind, mob);
            Assert.That(session.AttachedEntity, Is.EqualTo(mob));
            return mob;
        }
    }

    [Test]
    public async Task RuneInvocationAndTeleportAreCultSpecific()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true,
            Dirty = true,
            DummyTicker = true,
            InLobby = false,
        });
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var cult = server.System<BloodCultSystem>();
        var runes = server.System<CultRuneSystem>();
        var teleport = server.System<CultRuneTeleportSystem>();
        var sessions = await server.AddBloodCultTestPlayers(2);

        await server.WaitAssertion(() =>
        {
            var one = entities.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var two = entities.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var member = SpawnMember(sessions[0], one);
            var outsider = SpawnMember(sessions[1], two);
            var rune = runes.TrySpawnRune(member, map.GridCoords, Empower)!.Value;
            var runeEnt = (rune, entities.GetComponent<CultRuneComponent>(rune));
            Assert.That(runes.InvokeRune(runeEnt, outsider), Is.Not.Null);
            Assert.That(entities.HasComponent<BloodCultEmpoweredComponent>(outsider), Is.False);
            Assert.That(runes.InvokeRune(runeEnt, member), Is.Null);
            Assert.That(entities.HasComponent<BloodCultEmpoweredComponent>(member), Is.True);
            Assert.That(runes.InvokeRune(runeEnt, member), Is.EqualTo(Loc.GetString("cult-rune-cooldown")));

            var own = entities.SpawnEntity("CultRuneTeleport", map.GridCoords);
            var foreign = entities.SpawnEntity("CultRuneTeleport", map.GridCoords);
            cult.SetCultRule(own, one);
            cult.SetCultRule(foreign, two);
            entities.GetComponent<CultRuneTeleportComponent>(own).Name = "Own";
            entities.GetComponent<CultRuneTeleportComponent>(foreign).Name = "Foreign";
            Assert.That(teleport.CanTeleportTo(member, own), Is.True);
            Assert.That(teleport.CanTeleportTo(member, foreign), Is.False);
            Assert.That(teleport.TryGetTeleportRunes(out var destinations, member), Is.True);
            Assert.That(destinations, Has.Count.EqualTo(1));
        });
        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();

        EntityUid SpawnMember(ICommonSession session, EntityUid rule)
        {
            var mob = entities.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.CreateMind(session.UserId, "Rune tester"), mob);
            Assert.That(rules.Convert(rule, mob), Is.True);
            return mob;
        }
    }

    [Test]
    public async Task TeleportRuneRequiresOpenMenuAndCanRetryWhenBlocked()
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
        var cult = server.System<BloodCultSystem>();
        var runes = server.System<CultRuneSystem>();
        var ui = server.System<SharedUserInterfaceSystem>();

        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var user = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.GetOrCreateMind(pair.Player!.UserId), user);
            Assert.That(rules.Convert(rule, user), Is.True);
            server.System<SharedMapSystem>().SetTile(map.Grid.Owner, map.Grid.Comp, new Vector2i(6, 0), map.Tile.Tile);
            var source = SpawnRune("Origin", map.GridCoords);
            var destination = SpawnRune("Destination", map.GridCoords.Offset(new Vector2(6, 0)));
            var key = WizardTeleportUiKey.Key;
            var targetPosition = em.GetComponent<TransformComponent>(destination).Coordinates;

            SelectDestination();
            AssertNear(map.GridCoords);
            Assert.That(runes.InvokeRune((source, em.GetComponent<CultRuneComponent>(source)), user), Is.Null);
            Assert.That(ui.IsUiOpen(source, key, user), Is.True);
            Assert.That(ui.TryGetUiState<WizardTeleportState>(source, key, out var state), Is.True);
            Assert.That(state!.CloseOnSelection, Is.False);

            em.EnsureComponent<BlockTeleportComponent>(user);
            SelectDestination();
            AssertNear(map.GridCoords);
            Assert.That(ui.IsUiOpen(source, key, user), Is.True);

            em.RemoveComponent<BlockTeleportComponent>(user);
            SelectDestination();
            AssertNear(targetPosition);
            Assert.That(ui.IsUiOpen(source, key, user), Is.False);

            EntityUid SpawnRune(string name, EntityCoordinates coordinates)
            {
                var rune = em.SpawnEntity("CultRuneTeleport", coordinates);
                cult.SetCultRule(rune, rule);
                em.GetComponent<CultRuneTeleportComponent>(rune).Name = name;
                return rune;
            }

            void SelectDestination()
            {
                em.EventBus.RaiseLocalEvent(source, new WizardTeleportLocationSelectedMessage(em.GetNetEntity(destination), "Destination", null)
                {
                    Actor = user,
                    UiKey = key,
                }, true);
            }

            void AssertNear(EntityCoordinates expected)
            {
                var actual = em.GetComponent<TransformComponent>(user).Coordinates;
                Assert.That(actual.TryDistance(em, expected, out var distance), Is.True);
                Assert.That(distance, Is.LessThan(0.1f));
            }
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task SummoningRevalidatesCultAndParticipantsWhenSelectingTarget()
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
        var cult = server.System<BloodCultSystem>();
        var runes = server.System<CultRuneSystem>();
        var transform = server.System<SharedTransformSystem>();
        var ui = server.System<SharedUserInterfaceSystem>();
        var sessions = await server.AddBloodCultTestPlayers(3);

        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var otherRule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var distant = map.GridCoords.Offset(new Vector2(6, 0));
            var user = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.GetOrCreateMind(pair.Player!.UserId), user);
            Assert.That(rules.Convert(rule, user), Is.True);
            var helper = Spawn(sessions[0], rule, map.GridCoords);
            var target = Spawn(sessions[1], rule, distant);
            var foreign = Spawn(sessions[2], otherRule, distant);
            var rune = em.SpawnEntity("CultRuneSummoning", map.GridCoords);
            cult.SetCultRule(rune, rule);
            var targetStart = em.GetComponent<TransformComponent>(target).Coordinates;
            var foreignStart = em.GetComponent<TransformComponent>(foreign).Coordinates;

            Select(target);
            Assert.That(em.GetComponent<TransformComponent>(target).Coordinates, Is.EqualTo(targetStart));
            Assert.That(runes.InvokeRune((rune, em.GetComponent<CultRuneComponent>(rune)), user), Is.Null);
            Assert.That(ui.IsUiOpen(rune, WizardTeleportUiKey.Key, user), Is.True);
            Assert.That(ui.TryGetUiState<WizardTeleportState>(rune, WizardTeleportUiKey.Key, out var state), Is.True);
            Assert.That(state!.CloseOnSelection, Is.False,
                "The client must not close the menu before the server confirms the summon");
            Select(foreign);
            Assert.That(em.GetComponent<TransformComponent>(foreign).Coordinates, Is.EqualTo(foreignStart));
            transform.SetCoordinates(helper, distant);
            Select(target);
            Assert.That(em.GetComponent<TransformComponent>(target).Coordinates, Is.EqualTo(targetStart));
            Assert.That(ui.IsUiOpen(rune, WizardTeleportUiKey.Key, user), Is.True);

            transform.SetCoordinates(helper, map.GridCoords);
            em.EnsureComponent<BlockTeleportComponent>(target);
            Select(target);
            Assert.That(em.GetComponent<TransformComponent>(target).Coordinates, Is.EqualTo(targetStart));
            Assert.That(ui.IsUiOpen(rune, WizardTeleportUiKey.Key, user), Is.True);
            em.RemoveComponent<BlockTeleportComponent>(target);
            Select(target);
            Assert.That(em.GetComponent<TransformComponent>(target).Coordinates.TryDistance(em, map.GridCoords, out var dist), Is.True);
            Assert.That(dist, Is.LessThan(0.1f));
            Assert.That(ui.IsUiOpen(rune, WizardTeleportUiKey.Key, user), Is.False);
            transform.SetCoordinates(target, distant);
            var after = em.GetComponent<TransformComponent>(target).Coordinates;
            Select(target);
            Assert.That(em.GetComponent<TransformComponent>(target).Coordinates, Is.EqualTo(after));

            void Select(EntityUid selected)
            {
                em.EventBus.RaiseLocalEvent(rune, new WizardTeleportLocationSelectedMessage(em.GetNetEntity(selected), "Test", null)
                {
                    Actor = user,
                    UiKey = WizardTeleportUiKey.Key,
                }, true);
            }

            EntityUid Spawn(ICommonSession session, EntityUid owner, EntityCoordinates coordinates)
            {
                var mob = em.SpawnEntity(Human, coordinates);
                minds.TransferTo(minds.CreateMind(session.UserId, "Summoning test"), mob);
                Assert.That(rules.Convert(owner, mob), Is.True);
                return mob;
            }
        });
        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task TeleportSpellCannotFinishDuringDeconversion()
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
        var cult = server.System<BloodCultSystem>();
        var actions = server.System<SharedActionsSystem>();
        var ui = server.System<SharedUserInterfaceSystem>();
        EntityUid user = default, action = default, rune = default;

        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            user = em.SpawnEntity(Human, map.GridCoords);
            minds.TransferTo(minds.GetOrCreateMind(pair.Player!.UserId), user);
            Assert.That(rules.Convert(rule, user), Is.True);
            action = actions.AddAction(user, TeleportAction.Id)!.Value;
            actions.SetTemporary(action, true);
            server.System<SharedMapSystem>().SetTile(map.Grid.Owner, map.Grid.Comp, new Vector2i(6, 0), map.Tile.Tile);
            rune = em.SpawnEntity("CultRuneTeleport", map.GridCoords.Offset(new Vector2(6, 0)));
            cult.SetCultRule(rune, rule);
            em.GetComponent<CultRuneTeleportComponent>(rune).Name = "Test";
            StartTeleport();
        });

        await pair.RunTicksSync(30);
        await server.WaitAssertion(() =>
        {
            em.EnsureComponent<BloodCultDeconvertComponent>(user).NextUpdate = TimeSpan.MaxValue;
        });
        await pair.RunTicksSync(300);
        await server.WaitAssertion(() =>
        {
            var position = em.GetComponent<TransformComponent>(user).Coordinates;
            Assert.That(position.TryDistance(em, map.GridCoords, out var distance), Is.True);
            Assert.That(distance, Is.LessThan(0.1f));
            Assert.That(em.EntityExists(action), Is.True);
            em.RemoveComponent<BloodCultDeconvertComponent>(user);
            StartTeleport();
        });
        await pair.RunTicksSync(330);
        await server.WaitAssertion(() =>
        {
            var arrival = em.GetComponent<TransformComponent>(user).Coordinates;
            var destination = em.GetComponent<TransformComponent>(rune).Coordinates;
            Assert.That(arrival.TryDistance(em, destination, out var distance), Is.True);
            Assert.That(distance, Is.LessThan(0.1f));
            Assert.That(em.EntityExists(action), Is.False);
        });
        await pair.CleanReturnAsync();

        void StartTeleport()
        {
            em.EventBus.RaiseLocalEvent(action, new BloodCultTeleportEvent
            {
                Performer = user,
                Target = user,
                Action = (action, em.GetComponent<ActionComponent>(action)),
            }, true);
            Assert.That(ui.IsUiOpen(action, WizardTeleportUiKey.Key, user), Is.True);
            Assert.That(ui.TryGetUiState<WizardTeleportState>(action, WizardTeleportUiKey.Key, out var state), Is.True);
            Assert.That(state!.CloseOnSelection, Is.False);
            var runeComp = em.GetComponent<CultRuneTeleportComponent>(rune);
            runeComp.Name = string.Empty;
            em.EventBus.RaiseLocalEvent(action, new WizardTeleportLocationSelectedMessage(em.GetNetEntity(rune), "Test", null)
            {
                Actor = user,
                UiKey = WizardTeleportUiKey.Key,
            }, true);
            Assert.That(ui.IsUiOpen(action, WizardTeleportUiKey.Key, user), Is.True);
            runeComp.Name = "Test";
            em.EventBus.RaiseLocalEvent(action, new WizardTeleportLocationSelectedMessage(em.GetNetEntity(rune), "Test", null)
            {
                Actor = user,
                UiKey = WizardTeleportUiKey.Key,
            }, true);
            Assert.That(ui.IsUiOpen(action, WizardTeleportUiKey.Key, user), Is.False);
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task ApocalypseCancelsAndCanOnlyCompleteOnceForItsOwnCult(bool instantFinalAttempt)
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
        var cult = server.System<BloodCultSystem>();
        var runes = server.System<CultRuneSystem>();
        var transform = server.System<SharedTransformSystem>();
        var ticker = server.System<GameTicker>();
        var sessions = await server.AddBloodCultTestPlayers(3);
        EntityUid user = default, rune = default;
        CultRuneApocalypseComponent apocalypse = default!;

        await server.WaitAssertion(() =>
        {
            // An empty, unrelated cult exists first. Its population must not affect this rune.
            em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            foreach (var session in sessions)
            {
                var member = em.SpawnEntity(Human, map.GridCoords);
                minds.TransferTo(minds.CreateMind(session.UserId, "Apocalypse tester"), member);
                Assert.That(rules.Convert(rule, member), Is.True);
                if (session == sessions[0])
                    user = member;
            }

            rune = em.SpawnEntity("CultRuneApocalypse", map.GridCoords);
            cult.SetCultRule(rune, rule);
            apocalypse = em.GetComponent<CultRuneApocalypseComponent>(rune);
            apocalypse.InvokeTime = TimeSpan.FromSeconds(0.5);
            apocalypse.CultistsThreshold = 0.75f;
            apocalypse.GuaranteedEvents.Clear();
            apocalypse.PossibleEvents.Clear();
            apocalypse.PossibleEvents.Add("PowerGridCheck", 1);
            em.GetComponent<CultRuneComponent>(rune).ActivationDamage = null;
            server.System<UseDelaySystem>().SetLength(rune, TimeSpan.FromSeconds(0.1));

            Assert.That(runes.InvokeRune((rune, em.GetComponent<CultRuneComponent>(rune)), user), Is.Null);
            Assert.That(apocalypse.Active, Is.True);
            var repeated = new RuneInvokeEvent(sessions[1].AttachedEntity!.Value, cult.GetRuneInvokers(rune, 1f));
            em.EventBus.RaiseLocalEvent(rune, ref repeated);
            Assert.That(repeated.Handled, Is.False);
            transform.SetCoordinates(user, map.GridCoords.Offset(new Vector2(6, 0)));
        });

        await pair.RunTicksSync(30);
        await server.WaitAssertion(() =>
        {
            Assert.That(apocalypse.Active, Is.False);
            Assert.That(apocalypse.Used, Is.False);
            transform.SetCoordinates(user, map.GridCoords);

            apocalypse.InvokeTime = instantFinalAttempt ? TimeSpan.Zero : TimeSpan.FromSeconds(0.1);
            Assert.That(runes.InvokeRune((rune, em.GetComponent<CultRuneComponent>(rune)), user), Is.Null);
            if (instantFinalAttempt)
            {
                Assert.That(apocalypse.Active, Is.False);
                Assert.That(apocalypse.Used, Is.True);
            }
            else
            {
                Assert.That(apocalypse.Active, Is.True);
                for (var i = 1; i < 3; i++)
                    transform.SetCoordinates(sessions[i].AttachedEntity!.Value, map.GridCoords.Offset(new Vector2(6, 0)));
                Assert.That(runes.CanCompleteRune(rune, user), Is.True,
                    "Only the lead invoker must remain after the initial quorum starts the rune");
            }
        });
        await pair.RunTicksSync(30);
        await server.WaitAssertion(() =>
        {
            Assert.That(apocalypse.Active, Is.False);
            Assert.That(apocalypse.Used, Is.True);
            Assert.That(ticker.GetAddedGameRules().Any(x => em.GetComponent<MetaDataComponent>(x).EntityPrototype?.ID == "PowerGridCheck"), Is.False);
            Assert.That(runes.InvokeRune((rune, em.GetComponent<CultRuneComponent>(rune)), user), Is.Not.Null);
        });
        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();
    }
}
