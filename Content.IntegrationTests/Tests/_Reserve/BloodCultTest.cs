using System.Linq;
using Content.IntegrationTests.Pair;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server._Reserve.Antags.BloodCult.Constructs.SoulShard;
using Content.Server._Reserve.Antags.BloodCult.Objectives;
using Content.Server._Reserve.Antags.BloodCult.Runes.Empower;
using Content.Server._Reserve.GameTicking.Rules;
using Content.Server._Reserve.GameTicking.Rules.Components;
using Content.Server.Actions;
using Content.Server.Antag;
using Content.Server.Antag.Components;
using Content.Server.Body.Systems;
using Content.Server.Destructible;
using Content.Server.GameTicking;
using Content.Server.Mind;
using Content.Server.Station.Components;
using Content.Server.Station.Systems;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.BloodRites;
using Content.Shared._Reserve.Antags.BloodCult.CombatMark;
using Content.Shared._Reserve.Antags.BloodCult.Constructs;
using Content.Shared._Reserve.Antags.BloodCult.Runes;
using Content.Shared._Reserve.Antags.BloodCult.Runes.Components;
using Content.Shared.Actions.Events;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Destructible.Thresholds.Triggers;
using Content.Shared.DoAfter;
using Content.Shared.Humanoid;
using Content.Shared.Interaction;
using Content.Shared.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Speech.Muting;
using Content.Shared.Station.Components;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Melee;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Events;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve;

[Category("GameRuleTests")]
public sealed class BloodCultTest : InteractionTest
{
    private static readonly EntProtoId CultRuneOffering = "BloodCultRuneOffering";
    private static readonly EntProtoId Dagger = "BloodCultRitualDagger";
    private static readonly EntProtoId GameRule = "BloodCult";
    private static readonly EntProtoId TestStation = "TestStation";
    private static readonly EntProtoId Urist = "MobHuman";
    private static readonly EntProtoId RitesAura = "BloodRitesAura";
    private static readonly EntProtoId BarrierProto = "BloodCultBarrier";
    private static readonly EntProtoId ArtificerProto = "MobConstructArtificer";
    private static readonly EntProtoId JuggernautProto = "MobConstructJuggernaut";
    private static readonly EntProtoId StunActionProto = "ActionBloodCultStun";
    private static readonly EntProtoId StunAuraProto = "StunAura";

    protected override string PlayerPrototype => Urist;
    protected override PoolSettings Settings => new() { Connected = true, Dirty = true, DummyTicker = false };

    private ActionsSystem _actions = default!;
    private AntagSelectionSystem _antag = default!;
    private BloodCultRuleSystem _cultRule = default!;
    private BloodstreamSystem _bloodstream = default!;
    private BodySystem _body = default!;
    private DamageableSystem _damageable = default!;
    private GameTicker _ticker = default!;
    private MindSystem _mind = default!;
    private MobStateSystem _mobState = default!;
    private SharedMeleeWeaponSystem _melee = default!;
    private SharedSolutionContainerSystem _solution = default!;
    private StationSystem _station = default!;

    [SetUp]
    public override async Task Setup()
    {
        await base.Setup();

        _actions = SEntMan.System<ActionsSystem>();
        _antag = SEntMan.System<AntagSelectionSystem>();
        _cultRule = SEntMan.System<BloodCultRuleSystem>();
        _bloodstream = SEntMan.System<BloodstreamSystem>();
        _body = SEntMan.System<BodySystem>();
        _damageable = SEntMan.System<DamageableSystem>();
        _ticker = SEntMan.System<GameTicker>();
        _mind = SEntMan.System<MindSystem>();
        _mobState = SEntMan.System<MobStateSystem>();
        _melee = SEntMan.System<SharedMeleeWeaponSystem>();
        _solution = SEntMan.System<SharedSolutionContainerSystem>();
        _station = SEntMan.System<StationSystem>();
    }

    [Test]
    public async Task CultStartTest()
    {
        var coords = SEntMan.GetCoordinates(PlayerCoords);
        var dummy = await Server.AddDummySession();

        Entity<AntagSelectionComponent> antag = default;
        BloodCultRuleComponent rule = default!;
        EntityUid targetMindOwner = default;
        EntityUid cultistMob = default;
        Entity<MindComponent> cultistMind = default;

        await Server.WaitAssertion(() =>
        {
            var targetMind = AssignMind(ServerSession, SPlayer);
            targetMindOwner = targetMind.Owner;

            (antag, rule) = StartRule();
            Assert.That(rule.OfferingTarget, Is.EqualTo(targetMindOwner), "Blood cult rule didn't pick an offering target");
            Assert.That(_cultRule.IsTarget(SPlayer), Is.True, "Blood cult rule didn't recognize player as offering target");
            Assert.That(rule.TargetSacrificed, Is.False, "Target should not start as sacrificed");
            Assert.That(_cultRule.IsObjectiveFinished(), Is.False, "Objective should not start as finished");
            Assert.That(rule.EmergencyMarkersMode, Is.True, "Test map with no markers should use emergency markers mode");
            Assert.That(rule.EmergencyMarkersCount, Is.EqualTo(rule.RendingRunePlacementsAmount));

            (cultistMob, cultistMind) = SpawnWithMind(dummy, coords);
            _antag.ForceMakeAntag<BloodCultRuleComponent>(dummy, GameRule);

            Assert.That(_antag.GetAntagIdentifiers(antag).Count, Is.EqualTo(1));
            Assert.That(SEntMan.HasComponent<BloodCultistComponent>(cultistMob), Is.True);
            Assert.That(cultistMind.Comp.Objectives.Count, Is.EqualTo(1),
                $"Wrong number of objectives assigned to mind of {cultistMind.Comp.CharacterName}");
            var obj = FindObjectiveWith<PickBloodCultTargetComponent>(cultistMind.Comp);
            Assert.That(SEntMan.GetComponent<MetaDataComponent>(obj).EntityName,
                Does.Contain(SEntMan.GetComponent<MetaDataComponent>(SPlayer).EntityName),
                "Sacrifice objective does not include the target's name");

            // Killing the offering target without sacrificing on an Offering rune must NOT finish the objective.
            _mobState.ChangeMobState(SPlayer, MobState.Dead);
        });

        await RunSeconds(3f);

        await Server.WaitAssertion(() =>
        {
            Assert.That(rule.TargetSacrificed, Is.False, "Dying outside an offering rune must not set TargetSacrificed");
            Assert.That(_cultRule.IsObjectiveFinished(), Is.False, "Dying outside an offering rune must not finish objective");

            SEntMan.DeleteEntity(cultistMind);
            SEntMan.DeleteEntity(cultistMob);
            SEntMan.DeleteEntity(targetMindOwner);
            SEntMan.DeleteEntity(antag);
        });
    }

    [Test]
    public async Task CultConversionTest()
    {
        var coords = SEntMan.GetCoordinates(PlayerCoords);
        var dummies = await Server.AddDummySessions(2);

        Entity<AntagSelectionComponent> antag = default;
        EntityUid playerMind = default;
        EntityUid helper = default;
        EntityUid helperMind = default;
        EntityUid initiate = default;
        EntityUid initiateMind = default;
        EntityUid rune = default;

        await Server.WaitAssertion(() =>
        {
            var pMind = AssignMind(ServerSession, SPlayer);
            playerMind = pMind.Owner;
            var (h, hMind) = SpawnWithMind(dummies[0], coords);
            helper = h;
            helperMind = hMind.Owner;

            (antag, var rule) = StartRule();

            var def = antag.Comp.Definitions.First();
            Assert.That(_antag.IsEntityValid(SPlayer, def), Is.True, "Player entity wasn't valid");
            Assert.That(_antag.IsSessionValid(antag, ServerSession, def), Is.True, "Session wasn't valid");

            Assert.That(_antag.TryMakeAntag(antag, ServerSession, def, checkPref: false), Is.True, "Couldn't give main player cultist antag");
            Assert.That(_antag.TryMakeAntag(antag, dummies[0], def, checkPref: false), Is.True, "Couldn't give helper player cultist antag");

            // Spawn initiate after initial cultists are assigned so MakeCultist target rerolling cannot pick initiate.
            var (init, initMind) = SpawnWithMind(dummies[1], coords);
            initiate = init;
            initiateMind = initMind.Owner;

            Assert.That(_antag.GetAntagIdentifiers(antag).Count, Is.EqualTo(2), "Wrong number of cultists picked");
            Assert.That(SEntMan.HasComponent<BloodCultistComponent>(SPlayer), Is.True, "Main player did not get cultist");
            Assert.That(SEntMan.HasComponent<BloodCultistComponent>(helper), Is.True, "Helper player did not get cultist");
            Assert.That(SEntMan.HasComponent<BloodCultistComponent>(initiate), Is.False, "Initiate wrongly got cultist");
            Assert.That(_cultRule.IsTarget(initiate), Is.False, "Can't convert the sacrifice target");

            rune = SEntMan.SpawnAtPosition(CultRuneOffering, coords);
            var ev = new ActivateInWorldEvent(SPlayer, rune, true);
            SEntMan.EventBus.RaiseLocalEvent(rune, ev, true);
            Assert.That(ev.Handled, Is.True, "Failed to invoke offering rune for conversion");

            Assert.That(SEntMan.HasComponent<BloodCultistComponent>(initiate), Is.True, "Initiate was not converted");
            Assert.That(rule.TotalConversions, Is.EqualTo(1));
            Assert.That(_antag.GetAntagIdentifiers(antag).Count, Is.EqualTo(3), "Conversion didn't register antag");
        });

        await RunTicks(5);

        await Server.WaitPost(() =>
        {
            SEntMan.DeleteEntity(initiateMind);
            SEntMan.DeleteEntity(helperMind);
            SEntMan.DeleteEntity(playerMind);
            SEntMan.DeleteEntity(rune);
            SEntMan.DeleteEntity(initiate);
            SEntMan.DeleteEntity(helper);
            SEntMan.DeleteEntity(antag);
        });
    }

    [Test]
    public async Task CultSacrificeTest()
    {
        var coords = SEntMan.GetCoordinates(PlayerCoords);
        var dummies = await Server.AddDummySessions(3);

        Entity<AntagSelectionComponent> antag = default;
        BloodCultRuleComponent rule = default!;
        EntityUid targetMindOwner = default;
        var mobs = new EntityUid[dummies.Length];
        EntityUid rune = default;

        await Server.WaitAssertion(() =>
        {
            var targetMind = AssignMind(ServerSession, SPlayer);
            targetMindOwner = targetMind.Owner;

            (antag, rule) = StartRule();
            Assert.That(rule.OfferingTarget, Is.EqualTo(targetMindOwner), "Rule should pick the only player as target");
            Assert.That(rule.TargetSacrificed, Is.False, "Target should not start as sacrificed");

            var def = antag.Comp.Definitions.First();
            for (var i = 0; i < dummies.Length; i++)
            {
                var (mob, _) = SpawnWithMind(dummies[i], coords);
                _antag.MakeAntag(antag, dummies[i], def);
                Assert.That(SEntMan.HasComponent<BloodCultistComponent>(mob), Is.True, $"Dummy {i} should be a cultist");
                mobs[i] = mob;
            }

            Assert.That(_antag.GetAntagIdentifiers(antag).Count, Is.EqualTo(3));
            Assert.That(SEntMan.HasComponent<BloodCultistComponent>(SPlayer), Is.False, "Sacrifice target should not be a cultist");

            rune = SEntMan.SpawnAtPosition(CultRuneOffering, coords);

            var selfInvoke = new ActivateInWorldEvent(SPlayer, rune, true);
            SEntMan.EventBus.RaiseLocalEvent(rune, selfInvoke, true);
            Assert.That(selfInvoke.Handled, Is.False, "Non-cultist target shouldn't be able to invoke offering rune");

            var cultInvoke = new ActivateInWorldEvent(mobs[0], rune, true);
            SEntMan.EventBus.RaiseLocalEvent(rune, cultInvoke, true);
            Assert.That(cultInvoke.Handled, Is.True, "Failed to start offering rune sacrifice");
        });

        await RunSeconds(6f);

        await Server.WaitAssertion(() =>
        {
            Assert.That(rule.TargetSacrificed, Is.True, "Gamerule didn't record TargetSacrificed");
            Assert.That(rule.TotalSacrifices, Is.EqualTo(1));
            Assert.That(_cultRule.IsObjectiveFinished(), Is.True, "IsObjectiveFinished should be true after target sacrifice");
            Assert.That(_antag.GetAntagIdentifiers(antag).Count, Is.EqualTo(3), "Sacrifice should not have converted");

            var shard = GetFirst<SoulShardComponent>();
            if (_mind.TryGetMind(shard, out var shardMind, out _))
                SEntMan.DeleteEntity(shardMind);
            SEntMan.DeleteEntity(shard);

            foreach (var mob in mobs)
            {
                if (_mind.TryGetMind(mob, out var mobMind, out _))
                    SEntMan.DeleteEntity(mobMind);
                SEntMan.DeleteEntity(mob);
            }

            SEntMan.DeleteEntity(targetMindOwner);
            SEntMan.DeleteEntity(rune);
            SEntMan.DeleteEntity(antag);
        });
    }

    [Test]
    public async Task BloodOrbCraftAndDrainTest()
    {
        EntityUid rites = default;
        await Server.WaitPost(() =>
        {
            var cultist = SEntMan.EnsureComponent<BloodCultistComponent>(SPlayer);
            cultist.StoredBloodAmount = 100;

            rites = SEntMan.SpawnAtPosition(RitesAura, SEntMan.GetCoordinates(PlayerCoords));
            Assert.That(HandSys.TryPickupAnyHand(SPlayer, rites), Is.True);
            SUiSys.OpenUi(rites, BloodRitesUiKey.Key, SPlayer);
        });

        await RunTicks(5);
        await SendBui(BloodRitesUiKey.Key, new BloodRitesMessage("BloodOrb"), FromServer(rites));

        await Server.WaitAssertion(() =>
        {
            var cultist = SEntMan.GetComponent<BloodCultistComponent>(SPlayer);
            Assert.That(cultist.StoredBloodAmount.Float(), Is.EqualTo(50f), "Crafting BloodOrb should deduct 50 blood without refunding cost");

            var orb = GetFirst<BloodOrbComponent>();
            Assert.That(orb.Comp.StoredBlood.Float(), Is.EqualTo(50f));
            Assert.That(SEntMan.Deleted(rites), Is.True, "BloodRitesAura should be deleted when crafting");

            var rites2 = SEntMan.SpawnAtPosition(RitesAura, SEntMan.GetCoordinates(PlayerCoords));
            var drainEv = new AfterInteractEvent(SPlayer, rites2, orb.Owner, Position(orb.Owner), true);
            SEntMan.EventBus.RaiseLocalEvent(rites2, drainEv, true);
            Assert.That(drainEv.Handled, Is.True, "BloodRites should drain BloodOrb");

            Assert.That(cultist.StoredBloodAmount.Float(), Is.EqualTo(100f), "Draining BloodOrb should restore 50 stored blood");
            Assert.That(SEntMan.IsQueuedForDeletion(orb.Owner) || SEntMan.Deleted(orb.Owner), Is.True, "Drained BloodOrb should be queued for deletion");

            SEntMan.DeleteEntity(rites2);
        });
    }

    [Test]
    public async Task BloodCultPurifyEvilAndDaggerPurgeTest()
    {
        await AddAtmosphere();

        var coords = SEntMan.GetCoordinates(PlayerCoords);
        var dummy = await Server.AddDummySession();

        EntityUid helper = default;
        EntityUid helperMind = default;
        EntityUid dagger = default;
        EntityUid rune = default;
        EntityUid? stunAction = null;

        await Server.WaitPost(() =>
        {
            // Clear any barotrauma damage taken during round/client setup before AddAtmosphere().
            _damageable.ClearAllDamage(SPlayer);

            SEntMan.EnsureComponent<BloodCultistComponent>(SPlayer);
            stunAction = _actions.AddAction(SPlayer, StunActionProto);
            Assert.That(stunAction, Is.Not.Null);

            rune = SEntMan.SpawnAtPosition(CultRuneOffering, coords);

            (helper, var hMind) = SpawnWithMind(dummy, coords);
            helperMind = hMind.Owner;
            SEntMan.EnsureComponent<BloodCultistComponent>(helper);

            dagger = SEntMan.SpawnAtPosition(Dagger, coords);
            Assert.That(HandSys.TryPickupAnyHand(helper, dagger), Is.True);

            // Put Holywater into bloodstream (triggers Heart metabolism -> BloodCultPurifyEvil)
            // and into stomach (so dagger purge removes 5u from stomach).
            Assert.That(_bloodstream.TryAddToBloodstream(SPlayer, new Solution("Holywater", 20)), Is.True);
            foreach (var stomach in _body.GetBodyOrganEntityComps<StomachComponent>(SPlayer))
            {
                if (_solution.ResolveSolution(stomach.Owner, StomachSystem.DefaultSolutionName, ref stomach.Comp1.Solution, out _))
                    _solution.TryAddReagent(stomach.Comp1.Solution.Value, "Holywater", 15, out _);
            }
        });

        // Wait for metabolism tick (1s) + BloodCultDeconvertComponent startup.
        await RunSeconds(2.5f);

        TimeSpan endTimeBefore = default;
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.TryGetComponent<BloodCultDeconvertComponent>(SPlayer, out var deconvert), Is.True,
                "Holywater >= 15u should trigger BloodCultDeconvertComponent");
            Assert.That(deconvert!.DeconversionTime, Is.EqualTo(TimeSpan.FromSeconds(60)));
            endTimeBefore = deconvert.DeconversionEndTime;

            // Spells must be blocked while purifying.
            var spellAttempt = new ActionAttemptEvent(SPlayer);
            SEntMan.EventBus.RaiseLocalEvent(stunAction!.Value, ref spellAttempt);
            Assert.That(spellAttempt.Cancelled, Is.True, "Cult spells must be blocked while purifying");

            // Rune invocation must be blocked while purifying.
            var runeInvoke = new ActivateInWorldEvent(SPlayer, rune, true);
            SEntMan.EventBus.RaiseLocalEvent(rune, runeInvoke, true);
            Assert.That(runeInvoke.Handled, Is.False, "Cult rune invocation must be blocked while purifying");
        });

        // Advance past 4s so first dagger hit (+4s) leaves remaining < 60s, then second hit cancels deconversion.
        await RunSeconds(3f);

        await Server.WaitAssertion(() =>
        {
            var damageComp = SEntMan.GetComponent<DamageableComponent>(SPlayer);
            Assert.That(damageComp.TotalDamage.Float(), Is.EqualTo(0f));

            SCombatMode.SetInCombatMode(helper, true);
            var daggerMelee = SEntMan.GetComponent<MeleeWeaponComponent>(dagger);
            Assert.That(_melee.AttemptLightAttack(helper, dagger, daggerMelee, SPlayer), Is.True);

            Assert.That(damageComp.TotalDamage.Float(), Is.EqualTo(0f),
                "Ritual dagger hit on cultist should cancel melee damage");

            var deconvert = SEntMan.GetComponent<BloodCultDeconvertComponent>(SPlayer);
            Assert.That(deconvert.DeconversionEndTime, Is.EqualTo(endTimeBefore + TimeSpan.FromSeconds(4)),
                "Dagger hit should add +4s to DeconversionEndTime");

            var stomachHoly = 0f;
            foreach (var stomach in _body.GetBodyOrganEntityComps<StomachComponent>(SPlayer))
            {
                if (_solution.ResolveSolution(stomach.Owner, StomachSystem.DefaultSolutionName, ref stomach.Comp1.Solution, out var sol))
                    stomachHoly += sol.GetTotalPrototypeQuantity("Holywater").Float();
            }

            Assert.That(stomachHoly, Is.LessThanOrEqualTo(10f), "Dagger hit should purge 5u Holywater from stomach");

            // Reset cooldown and strike again so remaining >= DeconversionTime, cancelling deconversion.
            daggerMelee.NextAttack = TimeSpan.Zero;
            Assert.That(_melee.AttemptLightAttack(helper, dagger, daggerMelee, SPlayer), Is.True);
        });

        await RunTicks(2);

        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.HasComponent<BloodCultDeconvertComponent>(SPlayer), Is.False,
                "Second dagger hit should cancel BloodCultDeconvertComponent");
            Assert.That(SEntMan.HasComponent<BloodCultistComponent>(SPlayer), Is.True,
                "Cultist should remain converted after purification is cancelled");

            SEntMan.DeleteEntity(dagger);
            SEntMan.DeleteEntity(rune);
            SEntMan.DeleteEntity(helperMind);
            SEntMan.DeleteEntity(helper);
        });
    }

    [Test]
    public async Task BloodCultBarrierAndArtificerHealTest()
    {
        var coords = SEntMan.GetCoordinates(PlayerCoords);

        await Server.WaitAssertion(() =>
        {
            var barrier = SEntMan.SpawnAtPosition(BarrierProto, coords);
            var destructible = SEntMan.GetComponent<DestructibleComponent>(barrier);
            var damageTrigger = destructible.Thresholds
                .Select(t => t.Trigger)
                .OfType<DamageTrigger>()
                .First();
            Assert.That(damageTrigger.Damage.Float(), Is.EqualTo(300f), "BloodCultBarrier HP should be 300");

            var barrierPhys = SEntMan.GetComponent<PhysicsComponent>(barrier);
            var barrierFix = SEntMan.GetComponent<FixturesComponent>(barrier).Fixtures.Values.First();
            var playerPhys = SEntMan.GetComponent<PhysicsComponent>(SPlayer);
            var playerFix = SEntMan.GetComponent<FixturesComponent>(SPlayer).Fixtures.Values.First();

            var nonCultCollide = new PreventCollideEvent(barrier, SPlayer, barrierPhys, playerPhys, barrierFix, playerFix);
            SEntMan.EventBus.RaiseLocalEvent(barrier, ref nonCultCollide);
            Assert.That(nonCultCollide.Cancelled, Is.False, "Non-cultist should collide with BloodCultBarrier");

            SEntMan.EnsureComponent<BloodCultistComponent>(SPlayer);
            var cultCollide = new PreventCollideEvent(barrier, SPlayer, barrierPhys, playerPhys, barrierFix, playerFix);
            SEntMan.EventBus.RaiseLocalEvent(barrier, ref cultCollide);
            Assert.That(cultCollide.Cancelled, Is.True, "BloodCultist should pass through BloodCultBarrier");

            var artificer = SEntMan.SpawnAtPosition(ArtificerProto, coords);
            var juggernaut = SEntMan.SpawnAtPosition(JuggernautProto, coords);

            Assert.That(SEntMan.HasComponent<ArtificerHealComponent>(artificer), Is.True);
            var juggDamage = new DamageSpecifier();
            juggDamage.DamageDict["Blunt"] = 10;
            _damageable.TryChangeDamage(juggernaut, juggDamage, true);
            var damagedTotal = SEntMan.GetComponent<DamageableComponent>(juggernaut).TotalDamage.Float();
            Assert.That(damagedTotal, Is.EqualTo(10f));

            SCombatMode.SetInCombatMode(artificer, true);
            var artificerMelee = SEntMan.GetComponent<MeleeWeaponComponent>(artificer);
            Assert.That(_melee.AttemptLightAttack(artificer, artificer, artificerMelee, juggernaut), Is.True);
            Assert.That(SEntMan.GetComponent<DamageableComponent>(juggernaut).TotalDamage.Float(), Is.LessThan(damagedTotal),
                "Artificer attacking a construct should heal it instead of dealing damage");

            SEntMan.DeleteEntity(juggernaut);
            SEntMan.DeleteEntity(artificer);
            SEntMan.DeleteEntity(barrier);
        });
    }

    [Test]
    public async Task CultStealthNetworkingTest()
    {
        var coords = SEntMan.GetCoordinates(TargetCoords);
        EntityUid cultDummy = default;

        await Server.WaitPost(() =>
        {
            cultDummy = SEntMan.SpawnAtPosition(Urist, coords);
            SEntMan.EnsureComponent<BloodCultistComponent>(cultDummy);
            SEntMan.EnsureComponent<BloodCultistLeaderComponent>(cultDummy);
        });

        await RunTicks(10);

        await Client.WaitAssertion(() =>
        {
            var clientDummy = ToClient(cultDummy);
            Assert.That(CEntMan.EntityExists(clientDummy), Is.True);
            Assert.That(CEntMan.HasComponent<BloodCultistComponent>(clientDummy), Is.False,
                "Non-cultist client must not receive BloodCultistComponent state");
            Assert.That(CEntMan.HasComponent<BloodCultistLeaderComponent>(clientDummy), Is.False,
                "Non-cultist client must not receive BloodCultistLeaderComponent state");
        });

        await Server.WaitPost(() =>
        {
            SEntMan.EnsureComponent<BloodCultistComponent>(SPlayer);
        });

        await RunTicks(10);

        await Client.WaitAssertion(() =>
        {
            var clientDummy = ToClient(cultDummy);
            Assert.That(CEntMan.HasComponent<BloodCultistComponent>(clientDummy), Is.True,
                "Cultist client must receive BloodCultistComponent state");
            Assert.That(CEntMan.HasComponent<BloodCultistLeaderComponent>(clientDummy), Is.True,
                "Cultist client must receive BloodCultistLeaderComponent state");
        });

        await Server.WaitPost(() => SEntMan.DeleteEntity(cultDummy));
    }

    [Test]
    public async Task CultCombatMarkConsumeAndStunTest()
    {
        await AddAtmosphere();

        var coords = SEntMan.GetCoordinates(PlayerCoords);
        var victimCoords = SEntMan.GetCoordinates(TargetCoords);
        EntityUid attacker = default;
        EntityUid victim = default;
        EntityUid stunAura = default;
        EntityUid dagger = default;

        await Server.WaitPost(() =>
        {
            _damageable.ClearAllDamage(SPlayer);

            attacker = SEntMan.SpawnAtPosition(Urist, coords);
            SEntMan.EnsureComponent<BloodCultistComponent>(attacker);

            victim = SEntMan.SpawnAtPosition(Urist, victimCoords);
            stunAura = SEntMan.SpawnAtPosition(StunAuraProto, coords);
            dagger = SEntMan.SpawnAtPosition(Dagger, coords);

            Assert.That(HandSys.TryPickupAnyHand(attacker, stunAura), Is.True);
            SCombatMode.SetInCombatMode(attacker, true);

            var auraMelee = SEntMan.GetComponent<MeleeWeaponComponent>(stunAura);
            auraMelee.NextAttack = TimeSpan.Zero;
            Assert.That(_melee.AttemptLightAttack(attacker, stunAura, auraMelee, victim), Is.True);
        });

        await RunTicks(2);

        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.HasComponent<BloodCultCombatMarkComponent>(victim), Is.True,
                "StunAura hit should apply BloodCultCombatMarkComponent");
            Assert.That(SEntMan.HasComponent<MutedComponent>(victim), Is.True,
                "StunAura hit should mute the target");
            Assert.That(SEntMan.GetComponent<StaminaComponent>(victim).StaminaDamage, Is.GreaterThanOrEqualTo(35f));

            Assert.That(HandSys.TryPickupAnyHand(attacker, dagger), Is.True);
            var daggerMelee = SEntMan.GetComponent<MeleeWeaponComponent>(dagger);
            daggerMelee.NextAttack = TimeSpan.Zero;
            Assert.That(_melee.AttemptLightAttack(attacker, dagger, daggerMelee, victim), Is.True);
        });

        await RunTicks(2);

        float stamAfterConsume = 0f;
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.HasComponent<BloodCultCombatMarkComponent>(victim), Is.False,
                "Cult weapon hit must consume BloodCultCombatMarkComponent");
            Assert.That(SEntMan.HasComponent<StunnedComponent>(victim), Is.True,
                "Consuming BloodCultCombatMarkComponent at crit threshold must apply hard stun");
            stamAfterConsume = SEntMan.GetComponent<StaminaComponent>(victim).StaminaDamage;

            // A follow-up hit must NOT re-trigger the mark's stamina burst.
            var daggerMelee = SEntMan.GetComponent<MeleeWeaponComponent>(dagger);
            daggerMelee.NextAttack = TimeSpan.Zero;
            Assert.That(_melee.AttemptLightAttack(attacker, dagger, daggerMelee, victim), Is.True);
        });

        await RunTicks(2);

        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.GetComponent<StaminaComponent>(victim).StaminaDamage, Is.LessThanOrEqualTo(stamAfterConsume + 5f),
                "Consumed combat mark must not keep adding +60 stamina on subsequent hits");

            SEntMan.DeleteEntity(dagger);
            SEntMan.DeleteEntity(victim);
            SEntMan.DeleteEntity(attacker);
        });
    }

    [Test]
    public async Task CultRuneDrawingTest()
    {
        await AddAtmosphere();
        var gridCoords = MapData.GridCoords.Offset(new System.Numerics.Vector2(0.5f, 0.5f));
        Entity<AntagSelectionComponent> antag = default;
        EntityUid playerMind = default;
        EntityUid dagger = default;
        EntityUid station = default;

        await Server.WaitPost(() =>
        {
            station = SEntMan.Spawn(TestStation, MapCoordinates.Nullspace);
            _station.AddGridToStation(station, MapData.Grid);

            Transform.SetCoordinates(SPlayer, gridCoords);
            playerMind = AssignMind(ServerSession, SPlayer).Owner;
            (antag, _) = StartRule();
            _antag.ForceMakeAntag<BloodCultRuleComponent>(ServerSession, GameRule);

            dagger = SEntMan.SpawnAtPosition(Dagger, gridCoords);
            Assert.That(HandSys.TryPickupAnyHand(SPlayer, dagger), Is.True);
            SUiSys.OpenUi(dagger, RuneDrawerBuiKey.Key, SPlayer);
        });

        await RunTicks(3);
        await SendBui(RuneDrawerBuiKey.Key, new RuneDrawerSelectedMessage("BloodCultRuneEmpower"), FromServer(dagger));
        await RunTicks(2);

        double drawSeconds = 0;
        EntityUid unfinished = default;
        await Server.WaitAssertion(() =>
        {
            var drawing = GetFirst<CultRuneDrawingComponent>();
            unfinished = drawing.Owner;
            Assert.That(drawing.Comp.Rune?.Id, Is.EqualTo("BloodCultRuneEmpower"));
            drawSeconds = drawing.Comp.TimeRemaining.TotalSeconds;

            var interactEv = new InteractUsingEvent(SPlayer, dagger, unfinished, gridCoords);
            SEntMan.EventBus.RaiseLocalEvent(unfinished, interactEv, true);
            Assert.That(interactEv.Handled, Is.True, "Using Ritual Dagger on unfinished rune should start drawing DoAfter");
        });

        await RunSeconds((float) drawSeconds + 0.5f);

        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.Deleted(unfinished) || SEntMan.IsQueuedForDeletion(unfinished), Is.True,
                "Unfinished rune should be deleted once completed");

            var finishedRune = GetFirst<CultRuneEmpowerComponent>();
            Assert.That(SEntMan.EntityExists(finishedRune), Is.True,
                "Completed Empower rune should be spawned after drawing DoAfter finishes");

            SEntMan.DeleteEntity(finishedRune);
            SEntMan.DeleteEntity(dagger);
            SEntMan.DeleteEntity(playerMind);
            SEntMan.DeleteEntity(antag);
            SEntMan.DeleteEntity(station);
        });
    }

    [Test]
    public async Task FullDeconversionAndNetworkingTeardownTest()
    {
        await AddAtmosphere();

        var coords = SEntMan.GetCoordinates(TargetCoords);
        EntityUid cultDummyAfter = default;
        TimeSpan endWhileAlive = default;

        await Server.WaitPost(() =>
        {
            _damageable.ClearAllDamage(SPlayer);
            SEntMan.EnsureComponent<BloodCultistComponent>(SPlayer);
            SEntMan.EnsureComponent<BloodCultistLeaderComponent>(SPlayer);

            Assert.That(_bloodstream.TryAddToBloodstream(SPlayer, new Solution("Holywater", 20)), Is.True);
        });

        await RunSeconds(2.5f);

        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.TryGetComponent<BloodCultDeconvertComponent>(SPlayer, out var deconvert), Is.True,
                "Holywater should start BloodCultDeconvertComponent");
            endWhileAlive = deconvert!.DeconversionEndTime;

            // Kill cultist and verify deconversion timer pauses while dead.
            _mobState.ChangeMobState(SPlayer, MobState.Dead);
        });

        await RunSeconds(3f);

        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.TryGetComponent<BloodCultDeconvertComponent>(SPlayer, out var deconvert), Is.True,
                "Dead cultist should not complete deconversion while dead");
            Assert.That(deconvert!.DeconversionEndTime, Is.GreaterThan(endWhileAlive + TimeSpan.FromSeconds(2)),
                "DeconversionEndTime must advance/pause while cultist is dead");

            _mobState.ChangeMobState(SPlayer, MobState.Alive);
            deconvert.DeconversionEndTime = STiming.CurTime + TimeSpan.FromSeconds(1);
            deconvert.NextUpdate = STiming.CurTime;
        });

        await RunSeconds(2.5f);

        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.HasComponent<BloodCultistComponent>(SPlayer), Is.False,
                "Completed deconversion must remove BloodCultistComponent");
            Assert.That(SEntMan.HasComponent<BloodCultistLeaderComponent>(SPlayer), Is.False,
                "Completed deconversion must remove BloodCultistLeaderComponent");
            Assert.That(SEntMan.HasComponent<BloodCultDeconvertComponent>(SPlayer), Is.False,
                "Completed deconversion must remove BloodCultDeconvertComponent");

            cultDummyAfter = SEntMan.SpawnAtPosition(Urist, coords);
            SEntMan.EnsureComponent<BloodCultistComponent>(cultDummyAfter);
            SEntMan.EnsureComponent<BloodCultistLeaderComponent>(cultDummyAfter);
        });

        await RunTicks(10);

        await Client.WaitAssertion(() =>
        {
            Assert.That(CEntMan.HasComponent<BloodCultistComponent>(CPlayer), Is.False,
                "Deconverted player's own client entity must lose BloodCultistComponent");
            Assert.That(CEntMan.HasComponent<BloodCultistLeaderComponent>(CPlayer), Is.False,
                "Deconverted player's own client entity must lose BloodCultistLeaderComponent");

            var clientDummy = ToClient(cultDummyAfter);
            Assert.That(CEntMan.HasComponent<BloodCultistComponent>(clientDummy), Is.False,
                "Deconverted player client must stop receiving BloodCultistComponent state");
            Assert.That(CEntMan.HasComponent<BloodCultistLeaderComponent>(clientDummy), Is.False,
                "Deconverted player client must stop receiving BloodCultistLeaderComponent state");
        });

        await Server.WaitPost(() => SEntMan.DeleteEntity(cultDummyAfter));
    }

    private Entity<MindComponent> AssignMind(ICommonSession session, EntityUid mob)
    {
        var name = SEntMan.GetComponent<MetaDataComponent>(mob).EntityName;
        var mind = _mind.CreateMind(session.UserId, name);
        _mind.TransferTo(mind, mob);
        Assert.That(session.AttachedEntity, Is.EqualTo(mob));
        Assert.That(SEntMan.HasComponent<ActorComponent>(mob), Is.True);
        Assert.That(SEntMan.HasComponent<HumanoidAppearanceComponent>(mob), Is.True);
        Assert.That(_mind.GetMind(mob), Is.EqualTo(mind.Owner));
        return mind;
    }

    private (EntityUid, Entity<MindComponent>) SpawnWithMind(ICommonSession session, EntityCoordinates coords)
    {
        var mob = SEntMan.SpawnAtPosition(Urist, coords);
        var mind = AssignMind(session, mob);
        return (mob, mind);
    }

    private EntityUid FindObjectiveWith<T>(MindComponent mind) where T : IComponent
    {
        var query = SEntMan.GetEntityQuery<T>();
        foreach (var obj in mind.Objectives)
        {
            if (query.HasComp(obj))
                return obj;
        }

        throw new Exception($"No objective with {typeof(T)} found for mind of {mind.CharacterName}");
    }

    private (Entity<AntagSelectionComponent>, BloodCultRuleComponent) StartRule()
    {
        var station = SEntMan.Spawn(TestStation, MapCoordinates.Nullspace);
        _station.AddGridToStation(station, MapData.Grid);
        SEntMan.EnsureComponent<StationEventEligibleComponent>(station);

        if (!_ticker.StartGameRule(GameRule, out var rule))
            throw new Exception($"Failed to start gamerule {GameRule}");

        // BloodCult has a 60-120s start delay; calling StartGameRule again skips DelayedStartRuleComponent.
        if (!_ticker.StartGameRule(rule))
            throw new Exception($"Failed to immediately activate gamerule {GameRule}");

        var antag = (rule, SEntMan.GetComponent<AntagSelectionComponent>(rule));
        var ruleComp = SEntMan.GetComponent<BloodCultRuleComponent>(rule);
        return (antag, ruleComp);
    }

    private Entity<T> GetFirst<T>() where T : IComponent
    {
        var query = SEntMan.EntityQueryEnumerator<T>();
        foreach (var ent in query)
        {
            return ent;
        }

        throw new Exception($"Missing an entity with {typeof(T)}!");
    }
}
