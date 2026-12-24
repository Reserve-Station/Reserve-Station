// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes.Rending;
using Content.Server._Reserve.BloodCult.Gamerule;
using Content.Shared.Actions;
using Content.Shared.Mind;
using Content.Shared.Stacks;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.BloodCult;

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodCultInterruptionTest
{
    private static readonly EntProtoId TwistedConstruction = "ActionBloodCultTwistedConstruction";

    [TestCase(false)]
    [TestCase(true)]
    public async Task ConcurrentTransmutationCannotDuplicateOrReplaceDeletedTarget(bool deleteTarget)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true, InLobby = true });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var actions = server.System<SharedActionsSystem>();
        EntityUid target = default;
        var count = 0;

        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            target = em.SpawnEntity("SheetPlasteel", map.GridCoords);
            count = em.GetComponent<StackComponent>(target).Count;
            for (var i = 0; i < 2; i++)
            {
                var user = em.SpawnEntity("MobHuman", map.GridCoords);
                minds.TransferTo(minds.CreateMind(null, "Transmutation tester"), user);
                Assert.That(rules.Convert(rule, user), Is.True);
                var action = actions.AddAction(user, TwistedConstruction.Id)!.Value;
                Assert.That(actions.TryPerformAction(user, new RequestPerformActionEvent(em.GetNetEntity(action), em.GetNetEntity(target))), Is.True);
            }
            if (deleteTarget)
                em.DeleteEntity(target);
        });
        await pair.RunTicksSync(210);
        await server.WaitAssertion(() =>
        {
            Assert.That(em.EntityExists(target), Is.False);
            var created = em.EntityQuery<MetaDataComponent>().Where(x => x.EntityPrototype?.ID == "RunedMetal1").ToList();
            Assert.That(created, Has.Count.EqualTo(deleteTarget ? 0 : 1));
            if (!deleteTarget)
                Assert.That(em.GetComponent<StackComponent>(created[0].Owner).Count, Is.EqualTo(count));
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task LeadDisconnectPreventsFinalRitualCompletion()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true, InLobby = true });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var cult = server.System<BloodCultSystem>();
        var runes = server.System<CultRuneSystem>();
        Assert.That(server.ProtoMan.Index<EntityPrototype>("CultRuneDimensionalRending")
            .TryGetComponent<CultRuneComponent>(out var ritual, em.ComponentFactory), Is.True);
        var sessions = await server.AddBloodCultTestPlayers(ritual!.RequiredInvokers);
        EntityUid rune = default, rule = default;

        await server.WaitAssertion(() =>
        {
            rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            em.GetComponent<BloodCultRuleComponent>(rule).TargetSacrificed = true;
            foreach (var session in sessions)
            {
                var mob = em.SpawnEntity("MobHuman", map.GridCoords);
                minds.TransferTo(minds.CreateMind(session.UserId, "Ritual tester"), mob);
                Assert.That(rules.Convert(rule, mob), Is.True);
            }
            rune = em.SpawnEntity("CultRuneDimensionalRending", map.GridCoords);
            cult.SetCultRule(rune, rule);
            em.GetComponent<CultRuneRendingComponent>(rune).SummonTime = TimeSpan.FromSeconds(2);
            Assert.That(runes.InvokeRune((rune, em.GetComponent<CultRuneComponent>(rune)), sessions[0].AttachedEntity!.Value), Is.Null);
            Assert.That(em.GetComponent<CultRuneRendingComponent>(rune).Active, Is.True);
        });
        await server.RemoveDummySession(sessions[0]);
        await pair.RunTicksSync(100);
        await server.WaitAssertion(() =>
        {
            Assert.That(em.GetComponent<BloodCultRuleComponent>(rule).NarSieSummoned, Is.False);
            Assert.That(em.GetComponent<CultRuneRendingComponent>(rune).Active, Is.False);
            Assert.That(em.GetComponent<CultRuneRendingComponent>(rune).AudioEntity, Is.Null);
        });
        foreach (var session in sessions.Skip(1))
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();
    }
}
