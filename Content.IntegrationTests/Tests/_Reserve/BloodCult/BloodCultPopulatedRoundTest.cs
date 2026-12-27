// SPDX-License-Identifier: AGPL-3.0-or-later
using System.Linq;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes.Rending;
using Content.Server._Reserve.BloodCult.Gamerule;
using Content.Server.Antag.Components;
using Content.Server.Administration.Managers;
using Content.Shared.Administration;
using Content.Server.GameTicking;
using Content.Server.GameTicking.Presets;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.GameTicking.Components;
using Content.Shared.Inventory;
using Content.Shared.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Storage;
using Content.Shared.Verbs;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.BloodCult;

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodCultPopulatedRoundTest
{
    private const string TestSecretWeights = "TestBloodCultSecretWeights";

    [TestPrototypes]
    private const string Prototypes = """
        - type: weightedRandom
          id: TestBloodCultSecretWeights
          weights:
            BloodCult: 1
        """;

    [TestCase("BloodCult")]
    [TestCase("Secret")]
    public async Task BloodCultStartsAtMinimumPlayersAndAdminCanAssignAdditionalCultist(string preset)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true,
            Dirty = true,
            InLobby = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var ticker = server.System<GameTicker>();
        var cult = server.System<BloodCultSystem>();
        var minds = server.System<SharedMindSystem>();
        var inventory = server.System<InventorySystem>();
        var verbs = server.System<SharedVerbSystem>();
        server.CfgMan.SetCVar(CCVars.GameMap, "Atlas");
        // Fresh integration accounts do not have two hours of playtime. Only this test disables that gate.
        server.CfgMan.SetCVar(CCVars.GameRoleTimers, false);
        if (preset == "Secret")
            server.CfgMan.SetCVar(CCVars.SecretWeightPrototype, TestSecretWeights);

        Assert.That(server.ProtoMan.Index<EntityPrototype>("BloodCult")
            .TryGetComponent<GameRuleComponent>(out var cultRule, em.ComponentFactory), Is.True);
        var players = cultRule!.MinPlayers;
        // The connected test client is one of the players.
        var dummies = await server.AddBloodCultTestPlayers(players - 1);
        await pair.RunTicksSync(5);
        var volunteers = dummies.Take(5).ToArray();
        foreach (var volunteer in volunteers)
            await pair.SetAntagPreference("BloodCultist", true, volunteer.UserId);
        await pair.SetAntagPreference("BloodCultist", false);

        await server.WaitPost(() =>
        {
            ticker.SetGamePreset(preset);
            ticker.ToggleReadyAll(true);
            Assert.That(ticker.PlayerGameStatuses.Values.Count(x => x == PlayerGameStatus.ReadyToPlay), Is.EqualTo(players));
            // Exercise the non-forced normal start path, with the production minimum player count.
            ticker.StartRound();
        });
        await pair.RunTicksSync(15);

        await server.WaitAssertion(() =>
        {
            Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound));
            Assert.That(ticker.CurrentPreset?.ID, Is.EqualTo(preset));
            Assert.That(ticker.PlayerGameStatuses.Values.Count(x => x == PlayerGameStatus.JoinedGame), Is.EqualTo(players));
            var rule = ticker.GetActiveGameRules().Single(x => em.HasComponent<BloodCultRuleComponent>(x));
            var state = em.GetComponent<BloodCultRuleComponent>(rule);
            Assert.That(state.RitualAreas, Has.Count.EqualTo(3));
            Assert.That(state.Cultists.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(state.CultLeader, Is.Not.Null);
            Assert.That(state.Cultists.Count(x => em.HasComponent<BloodCultLeaderComponent>(x)), Is.EqualTo(1));
            Assert.That(state.OfferingTarget, Is.Not.Null);
            Assert.That(state.Cultists.Contains(state.OfferingTarget!.Value), Is.False);
            foreach (var member in state.Cultists)
            {
                Assert.That(volunteers.Any(s => s.AttachedEntity == member), Is.True, "Unconsenting roundstart cultist");
                Assert.That(cult.GetRule(member)?.Owner, Is.EqualTo(rule));
                Assert.That(minds.GetMind(member), Is.Not.Null);
                Assert.That(inventory.TryGetSlotEntity(member, "back", out var backpack), Is.True);
                var items = em.GetComponent<StorageComponent>(backpack!.Value).Container.ContainedEntities;
                Assert.That(items.Any(item => em.GetComponent<MetaDataComponent>(item).EntityPrototype?.ID == "BloodCultRitualDagger"), Is.True);
                Assert.That(items.Any(item => em.GetComponent<MetaDataComponent>(item).EntityPrototype?.ID == "RunedMetal20"), Is.True);
            }

            // Execute the actual admin context-menu verb, not a direct Convert call.
            var admin = pair.Player!.AttachedEntity!.Value;
            var target = dummies.Skip(5).First(x => x.AttachedEntity != null).AttachedEntity!.Value;
            Assert.That(cult.IsCultist(target), Is.False);
            var expected = "063. " + Loc.GetString("admin-verb-text-make-bloodcultist");
            var menu = verbs.GetLocalVerbs(target, admin, typeof(Verb), force: true);
            var assignment = menu.Single(x => x.Text == expected);
            var oldCount = state.Cultists.Count;
            verbs.ExecuteVerb(assignment, admin, target, forced: true);
            Assert.That(cult.IsCultist(target), Is.True);
            Assert.That(cult.GetRule(target)?.Owner, Is.EqualTo(rule));
            Assert.That(state.Cultists.Count, Is.EqualTo(oldCount + 1));
            Assert.That(em.GetComponent<AntagSelectionComponent>(rule).AssignedMinds.Count, Is.EqualTo(oldCount + 1));
            Assert.That(verbs.GetLocalVerbs(target, admin, typeof(Verb), force: true).Any(x => x.Text == expected), Is.False);
            Assert.That(state.Cultists.Count(x => em.HasComponent<BloodCultLeaderComponent>(x)), Is.EqualTo(1));
            TestContext.Out.WriteLine($"ROUND_QA preset=BloodCult players={players} natural={oldCount} adminAssigned={state.Cultists.Count} zones={state.RitualAreas.Count}");

            var rules = server.System<BloodCultRuleSystem>();
            var mobs = server.System<MobStateSystem>();
            var rival = ticker.AddGameRule("BloodCultMidround");
            // Keep the membership deterministic; the test converts a specific rival below.
            em.GetComponent<AntagSelectionComponent>(rival).AssignmentComplete = true;
            Assert.That(ticker.StartGameRule(rival), Is.True);
            // Roundstart jobs can generate bodies without the HardCritical state.
            // Use a standard human for the death/revival part of this test.
            var rivalMember = em.SpawnEntity("MobHuman", em.GetComponent<TransformComponent>(target).Coordinates);
            minds.TransferTo(minds.CreateMind(null, "Rival cultist"), rivalMember);
            Assert.That(rules.Convert(rival, rivalMember), Is.True);
            mobs.ChangeMobState(rivalMember, MobState.Dead);
            Assert.That(em.GetComponent<BloodCultRuleComponent>(rival).WinCondition,
                Is.EqualTo(CultWinCondition.Failure));
            Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound),
                "A still-living cult must be able to finish its objectives");

            mobs.ChangeMobState(rivalMember, MobState.HardCritical);
            Assert.That(mobs.IsHardCritical(rivalMember), Is.True);
            foreach (var member in state.Cultists.ToArray())
                mobs.ChangeMobState(member, MobState.Dead);
            Assert.That(state.WinCondition, Is.EqualTo(CultWinCondition.Failure));
            Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound),
                "A critically injured cultist is not dead");
            mobs.ChangeMobState(rivalMember, MobState.Dead);
            Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.PostRound));
        });
        await pair.RunTicksSync(10);
        await server.WaitPost(() => ticker.SetGamePreset((GamePresetPrototype?) null));
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task MidroundSummoningVictorySurvivesHarvesterTransformation()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, InLobby = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var ticker = server.System<GameTicker>();
        var rules = server.System<BloodCultRuleSystem>();
        var mobs = server.System<MobStateSystem>();
        server.CfgMan.SetCVar(CCVars.GameMap, "Atlas");
        var dummies = await server.AddBloodCultTestPlayers(2);
        await pair.RunTicksSync(5);
        await server.WaitPost(() =>
        {
            ticker.SetGamePreset("Sandbox");
            ticker.ToggleReadyAll(true);
            ticker.StartRound(true);
        });
        await pair.RunTicksSync(10);

        await server.WaitAssertion(() =>
        {
            Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound));
            Assert.That(ticker.StartGameRule("BloodCultMidround", out var winner), Is.True);
            var rival = ticker.AddGameRule("BloodCultMidround");
            // Keep the membership deterministic; the test converts a specific rival below.
            em.GetComponent<AntagSelectionComponent>(rival).AssignmentComplete = true;
            Assert.That(ticker.StartGameRule(rival), Is.True);
            var caller = dummies[0].AttachedEntity!.Value;
            var rivalMember = dummies[1].AttachedEntity!.Value;
            Assert.That(rules.Convert(winner, caller), Is.True);
            Assert.That(rules.Convert(rival, rivalMember), Is.True);
            var state = em.GetComponent<BloodCultRuleComponent>(winner);
            state.TargetSacrificed = true;

            var summoned = new BloodCultNarsieSummonedEvent(caller);
            em.EventBus.RaiseEvent(EventSource.Local, ref summoned);
            Assert.That(state.NarSieSummoned, Is.True);
            Assert.That(state.Cultists, Is.Empty);
            Assert.That(em.GetComponent<MetaDataComponent>(dummies[0].AttachedEntity!.Value)
                .EntityPrototype?.ID, Is.EqualTo("ConstructHarvester"));
            Assert.That(state.WinCondition, Is.EqualTo(CultWinCondition.Win),
                "Transforming the summoners must not report a cult defeat");

            mobs.ChangeMobState(rivalMember, MobState.Dead);
            Assert.That(em.GetComponent<BloodCultRuleComponent>(rival).WinCondition,
                Is.EqualTo(CultWinCondition.Failure));
            Assert.That(state.WinCondition, Is.EqualTo(CultWinCondition.Win));
            Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound));

            var rivalState = em.GetComponent<BloodCultRuleComponent>(rival);
            mobs.ChangeMobState(rivalMember, MobState.Alive);
            Assert.That(rivalState.WinCondition, Is.EqualTo(CultWinCondition.Draw),
                "A revived cultist brings a midround cult back into contention");
            Assert.That(state.WinCondition, Is.EqualTo(CultWinCondition.Win));

            mobs.ChangeMobState(rivalMember, MobState.Dead);
            Assert.That(rivalState.WinCondition, Is.EqualTo(CultWinCondition.Failure));
            Assert.That(rules.Convert(rival, pair.Player!.AttachedEntity!.Value), Is.True);
            Assert.That(rivalState.WinCondition, Is.EqualTo(CultWinCondition.Draw),
                "A living recruit can also bring a midround cult back into contention");

            ticker.EndRound();
            Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.PostRound));
            Assert.That(state.WinCondition, Is.EqualTo(CultWinCondition.Win));
        });
        await server.WaitPost(() => ticker.SetGamePreset((GamePresetPrototype?) null));
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task AdminCanCreateCultInNonCultRound()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, InLobby = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var ticker = server.System<GameTicker>();
        var cult = server.System<BloodCultSystem>();
        var verbs = server.System<SharedVerbSystem>();
        server.CfgMan.SetCVar(CCVars.GameMap, "Atlas");
        var dummies = await server.AddBloodCultTestPlayers(3);
        await pair.RunTicksSync(5);
        await server.WaitPost(() =>
        {
            ticker.SetGamePreset("Sandbox");
            ticker.ToggleReadyAll(true);
            ticker.StartRound(true);
        });
        await pair.RunTicksSync(10);

        await server.WaitAssertion(() =>
        {
            Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound));
            Assert.That(ticker.CurrentPreset?.ID, Is.EqualTo("Sandbox"));
            Assert.That(ticker.GetActiveGameRules().Any(x => em.HasComponent<BloodCultRuleComponent>(x)), Is.False);
            var admin = pair.Player!.AttachedEntity!.Value;
            var expected = "063. " + Loc.GetString("admin-verb-text-make-bloodcultist");
            var first = dummies[0].AttachedEntity!.Value;
            var second = dummies[1].AttachedEntity!.Value;
            var ordinary = dummies[2].AttachedEntity!.Value;

            var adminManager = server.ResolveDependency<IAdminManager>();
            if (adminManager.HasAdminFlag(dummies[2], AdminFlags.Fun))
                adminManager.DeAdmin(dummies[2]);
            Assert.That(adminManager.HasAdminFlag(dummies[2], AdminFlags.Fun), Is.False);
            Assert.That(verbs.GetLocalVerbs(second, ordinary, typeof(Verb), force: true).Any(x => x.Text == expected), Is.False);
            Assign(first);
            var rule = cult.GetRule(first)!.Value;
            Assert.That(ticker.IsGameRuleActive(rule.Owner), Is.True);
            Assert.That(em.GetComponent<MetaDataComponent>(rule.Owner).EntityPrototype?.ID, Is.EqualTo("BloodCultMidround"));
            Assert.That(rule.Comp.CultLeader, Is.EqualTo(first));
            Assert.That(rule.Comp.RitualAreas, Has.Count.EqualTo(3));
            Assert.That(rule.Comp.OfferingTarget, Is.Not.Null);
            Assert.That(rule.Comp.OfferingTarget, Is.Not.EqualTo(first));
            Assign(second);
            Assert.That(cult.GetRule(second)?.Owner, Is.EqualTo(rule.Owner));
            Assert.That(rule.Comp.Cultists, Has.Count.EqualTo(2));
            Assert.That(rule.Comp.CultLeader, Is.EqualTo(first));
            Assert.That(rule.Comp.OfferingTarget, Is.Not.EqualTo(second));
            Assert.That(cult.IsCultist(ordinary), Is.False);

            void Assign(EntityUid target)
            {
                var menu = verbs.GetLocalVerbs(target, admin, typeof(Verb), force: true);
                verbs.ExecuteVerb(menu.Single(x => x.Text == expected), admin, target, forced: true);
            }
        });
        await pair.RunTicksSync(10);
        await server.WaitPost(() => ticker.SetGamePreset((GamePresetPrototype?) null));
        await pair.CleanReturnAsync();
    }
}
