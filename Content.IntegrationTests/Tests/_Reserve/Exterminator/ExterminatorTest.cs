#nullable enable
using System.Linq;
using System.Numerics;
using Content.Shared._Trauma.Throwing;
using Content.Shared.Throwing;
using Content.Shared._Shitmed.Medical.Surgery.Consciousness.Components;
using Content.Shared.Hands.Components;
using Content.Server._Reserve.Exterminator;
using Content.Server.Body.Components;
using Content.Server.Antag.Components;
using Content.Server.Ghost.Roles;
using Content.Server.Ghost.Roles.Components;
using Content.Shared.GameTicking.Components;
using Content.Shared.Ghost;
using Content.Shared.Players;
using Content.Server.Objectives.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.StatusEffectNew;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Roles;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Exterminator;

[TestFixture]
public sealed class ExterminatorTest
{
    [Test]
    public async Task BloodLossDoesNotHarmFlesh()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await pair.CreateTestMap();
        var blood = server.System<SharedBloodstreamSystem>();
        var damage = server.System<DamageableSystem>();
        var states = server.System<MobStateSystem>();
        var status = server.System<StatusEffectsSystem>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        EntityUid flesh = default;
        EntityUid control = default;
        await server.WaitAssertion(() =>
        {
            control = entities.SpawnEntity("MobHumanTerminator", map.GridCoords);
            flesh = entities.SpawnEntity("MobHumanTerminator", map.GridCoords);
            var damageable = entities.GetComponent<DamageableComponent>(flesh);
            Assert.That(damageable.Damage.DamageDict.ContainsKey("Bloodloss"), Is.False);
            Assert.That(blood.GetBloodLevel(flesh), Is.GreaterThan(0));
            Assert.That(blood.TryModifyBloodLevel(flesh, -10000), Is.True);
            Assert.That(blood.GetBloodLevel(flesh), Is.EqualTo(0));
            var type = prototypes.Index<DamageTypePrototype>("Bloodloss");
            damage.TryChangeDamage(flesh, new DamageSpecifier(type, FixedPoint2.New(1000)), true);
            Assert.That(damageable.TotalDamage, Is.EqualTo(FixedPoint2.Zero));
        });
        await pair.RunTicksSync(240);
        await server.WaitAssertion(() =>
        {
            Assert.That(states.IsAlive(flesh), Is.True);
            Assert.That(blood.GetBloodLevel(flesh), Is.LessThan(0.1f));
            Assert.That(status.HasStatusEffect(flesh, SharedBloodstreamSystem.Bloodloss), Is.False);
            var drainedDamage = entities.GetComponent<DamageableComponent>(flesh);
            var controlDamage = entities.GetComponent<DamageableComponent>(control);
            Assert.That(drainedDamage.Damage.DamageDict.ContainsKey("Bloodloss"), Is.False);
            Assert.That(drainedDamage.Damage.DamageDict, Is.EqualTo(controlDamage.Damage.DamageDict));
        });
        await pair.CleanReturnAsync();
    }


    [TestCase("MobHuman")]
    [TestCase("MobHumanTerminator")]
    [TestCase("MobTerminatorEndoskeleton")]
    public async Task ThrownItemsSurviveThrowerDeletion(string prototype)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await pair.CreateTestMap();
        var throwing = server.System<ThrowingSystem>();
        await server.WaitAssertion(() =>
        {
            var thrower = entities.SpawnEntity(prototype, map.GridCoords);
            var other = entities.SpawnEntity("MobHuman", map.GridCoords);
            var item = entities.SpawnEntity("Crowbar", map.GridCoords);
            var otherItem = entities.SpawnEntity("Crowbar", map.GridCoords);
            throwing.TryThrow(item, new Vector2(30, 0), user: thrower, pushbackRatio: 0, recoil: false);
            throwing.TryThrow(otherItem, new Vector2(0, 30), user: other, pushbackRatio: 0, recoil: false);
            Assert.That(entities.GetComponent<ThrownItemComponent>(item).Thrower, Is.EqualTo(thrower));
            Assert.That(entities.GetComponent<PredictedThrownItemComponent>(item).Thrower, Is.EqualTo(thrower));

            entities.DeleteEntity(thrower);

            Assert.That(entities.GetComponent<ThrownItemComponent>(item).Thrower, Is.Null);
            Assert.That(entities.GetComponent<PredictedThrownItemComponent>(item).Thrower, Is.Null);
            Assert.That(entities.GetComponent<ThrownItemComponent>(otherItem).Thrower, Is.EqualTo(other));
            Assert.That(entities.GetComponent<PredictedThrownItemComponent>(otherItem).Thrower, Is.EqualTo(other));
        });
        await pair.RunTicksSync(5);
        await pair.CleanReturnAsync();
    }

    [TestCase("Heat", 100, 1, true)]
    [TestCase("Blunt", 200, 1, true)]
    [TestCase("Blunt", 1000, 5, false)]
    public async Task FleshRevealsEndoskeletonAndPreservesMind(string damageType, int threshold, int hit, bool ignoreResistances)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entities = server.EntMan;
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var map = await pair.CreateTestMap();
        var damage = server.System<DamageableSystem>();
        var minds = server.System<SharedMindSystem>();
        var roles = server.System<SharedRoleSystem>();
        var states = server.System<MobStateSystem>();
        EntityUid flesh = default;
        EntityUid mindId = default;

        await server.WaitAssertion(() =>
        {
            var target = entities.SpawnEntity("MobHuman", map.GridCoords);
            var victim = minds.CreateMind(null, "Exterminator target");
            minds.TransferTo(victim.Owner, target);
            flesh = entities.SpawnEntity("MobHumanTerminator", map.GridCoords);
            var mind = minds.CreateMind(null, "Exterminator");
            mindId = mind.Owner;
            minds.TransferTo(mind.Owner, flesh);
            roles.MindAddRole(mind.Owner, "MindRoleTerminator");
            entities.AddComponent<TargetOverrideComponent>(flesh).Target = victim.Owner;
            Assert.That(minds.TryAddObjective(mind.Owner, mind.Comp, "TerminateObjective"), Is.True);
            Assert.That(minds.TryAddObjective(mind.Owner, mind.Comp, "ShutDownObjective"), Is.True);
            Assert.That(entities.HasComponent<RespiratorComponent>(flesh), Is.False);
            Assert.That(states.IsAlive(flesh), Is.True);

            var type = prototypes.Index<DamageTypePrototype>(damageType);
            damage.TryChangeDamage(flesh, new DamageSpecifier(type, FixedPoint2.New(threshold - hit)), ignoreResistances);
            if (!ignoreResistances)
                Assert.That(entities.GetComponent<DamageableComponent>(flesh).Damage.DamageDict["Blunt"], Is.EqualTo(FixedPoint2.New(199)));
            Assert.That(states.IsAlive(flesh), Is.True);
            Assert.That(mind.Comp.OwnedEntity, Is.EqualTo(flesh));
            damage.TryChangeDamage(flesh, new DamageSpecifier(type, FixedPoint2.New(hit)), ignoreResistances);
        });
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            var mind = entities.GetComponent<MindComponent>(mindId);
            Assert.That(mind.OwnedEntity, Is.Not.Null);
            var endo = mind.OwnedEntity!.Value;
            Assert.That(endo, Is.Not.EqualTo(flesh));
            Assert.That(entities.EntityExists(flesh), Is.False);
            var thrown = entities.AllEntityQueryEnumerator<ThrownItemComponent>();
            while (thrown.MoveNext(out _, out var thrownItem))
                Assert.That(thrownItem.Thrower, Is.Not.EqualTo(flesh));
            var predicted = entities.AllEntityQueryEnumerator<PredictedThrownItemComponent>();
            while (predicted.MoveNext(out _, out var predictedItem))
                Assert.That(predictedItem.Thrower, Is.Not.EqualTo(flesh));
            Assert.That(entities.HasComponent<ExterminatorEndoskeletonComponent>(endo), Is.True);
            Assert.That(states.IsAlive(endo), Is.True);
            Assert.That(entities.HasComponent<ConsciousnessComponent>(endo), Is.False);
            Assert.That(entities.HasComponent<HandsComponent>(endo), Is.False);
            Assert.That(mind.Objectives, Has.Count.EqualTo(2));
            var blunt = prototypes.Index<DamageTypePrototype>("Blunt");
            damage.TryChangeDamage(endo, new DamageSpecifier(blunt, FixedPoint2.New(200)), ignoreResistances);
            if (!ignoreResistances)
            {
                Assert.That(entities.GetComponent<DamageableComponent>(endo).Damage.DamageDict["Blunt"], Is.EqualTo(FixedPoint2.New(195)));
                Assert.That(states.IsDead(endo), Is.False);
                damage.TryChangeDamage(endo, new DamageSpecifier(blunt, FixedPoint2.New(10)));
            }
        });
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            var mind = entities.GetComponent<MindComponent>(mindId);
            Assert.That(mind.OwnedEntity is { } body && entities.HasComponent<ExterminatorEndoskeletonComponent>(body), Is.False);
        });
        await pair.CleanReturnAsync();
    }
    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    public async Task TargetedGhostRoleAssignsObjectiveOrCancels(bool removeTarget, bool recoverTarget)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true,
            Dirty = true,
            DummyTicker = false
        });
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<ExterminatorRuleSystem>();
        var ghosts = server.System<GhostRoleSystem>();
        var states = server.System<MobStateSystem>();
        var session = pair.Player!;
        EntityUid target = default;
        EntityUid targetMind = default;
        EntityUid rule = default;
        EntityUid spawner = default;
        EntityUid observer = default;

        await server.WaitAssertion(() =>
        {
            target = entities.SpawnEntity("MobHuman", map.GridCoords);
            var victim = minds.CreateMind(null, "Selected target");
            targetMind = victim.Owner;
            minds.TransferTo(victim.Owner, target);
            // Another valid humanoid must not replace the explicit target.
            var other = entities.SpawnEntity("MobHuman", map.GridCoords);
            var otherMind = minds.CreateMind(null, "Other target");
            minds.TransferTo(otherMind.Owner, other);
            observer = entities.SpawnEntity("MobObserver", map.GridCoords);
            var playerMind = minds.GetOrCreateMind(session.UserId);
            minds.TransferTo(playerMind.Owner, observer, ghostCheckOverride: true);
            Assert.That(rules.CanTarget(target), Is.True);
            Assert.That(rules.CanTarget(observer), Is.False);
            entities.AddComponent<AntagImmuneComponent>(target);
            Assert.That(rules.CanTarget(target), Is.False);
            Assert.That(rules.TryCreateTargetedSpawner(target, out _), Is.False);
            entities.RemoveComponent<AntagImmuneComponent>(target);
            Assert.That(rules.TryCreateTargetedSpawner(target, out rule), Is.True);
            var comp = entities.GetComponent<ExterminatorRuleComponent>(rule);
            Assert.That(comp.TargetMind, Is.EqualTo(targetMind));
            Assert.That(comp.Spawner, Is.Not.Null);
            spawner = comp.Spawner!.Value;
        });
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            if (recoverTarget)
            {
                states.ChangeMobState(target, MobState.HardCritical);
                var roleId = entities.GetComponent<GhostRoleComponent>(spawner).Identifier;
                Assert.That(ghosts.Takeover(session, roleId), Is.False);
                Assert.That(session.AttachedEntity, Is.EqualTo(observer));
                Assert.That(entities.HasComponent<EndedGameRuleComponent>(rule), Is.False);
                Assert.That(entities.EntityExists(spawner), Is.True);
                Assert.That(rules.CanTarget(target), Is.False);
                states.ChangeMobState(target, MobState.Alive);
            }
            if (removeTarget)
                entities.DeleteEntity(target);
            var id = entities.GetComponent<GhostRoleComponent>(spawner).Identifier;
            Assert.That(ghosts.Takeover(session, id), Is.EqualTo(!removeTarget));
            if (removeTarget)
            {
                Assert.That(session.AttachedEntity, Is.EqualTo(observer));
                Assert.That(entities.HasComponent<EndedGameRuleComponent>(rule), Is.True);
            }
            else
            {
                Assert.That(entities.HasComponent<ExterminatorFleshComponent>(session.AttachedEntity), Is.True);
                var mind = entities.GetComponent<MindComponent>(session.ContentData()!.Mind!.Value);
                Assert.That(mind.Objectives, Has.Count.EqualTo(2));
                Assert.That(mind.Objectives.Any(obj =>
                    entities.TryGetComponent<TargetObjectiveComponent>(obj, out var objective)
                    && objective.Target == targetMind), Is.True);
                Assert.That(entities.GetComponent<AntagSelectionComponent>(rule).AssignedMinds, Has.Count.EqualTo(1));
            }
        });
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() => Assert.That(entities.EntityExists(spawner), Is.False));
        await pair.CleanReturnAsync();
    }
}
