using System.Linq;
using Content.Server.Body.Systems;
using Content.Shared.Actions;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Components;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Systems;
using Content.Shared.Body.Part;
using Content.Shared.Mobs.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SlimeHeadRegrowthTest
{
    [Test]
    public async Task SlimeCanRegrowHead()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = entities.System<BodySystem>();
        var wounds = entities.System<WoundSystem>();
        var actions = entities.System<SharedActionsSystem>();
        var mobs = entities.System<MobStateSystem>();
        var map = await pair.CreateTestMap();
        var timing = server.ResolveDependency<IGameTiming>();
        EntityUid slime = default;
        EntityUid oldHead = default;

        await server.WaitAssertion(() =>
        {
            slime = entities.SpawnEntity("MobSlimePerson", map.GridCoords);
            oldHead = body.GetBodyChildrenOfType(slime, BodyPartType.Head).Single().Id;
            Assert.That(body.TryGetParentBodyPart(oldHead, out var chest, out _), Is.True);
            wounds.DestroyWoundable(chest!.Value, oldHead, entities.GetComponent<WoundableComponent>(oldHead));
            Assert.That(body.GetBodyPartCount(slime, BodyPartType.Head), Is.Zero);
            Assert.That(mobs.IsAlive(slime), Is.True);
        });

        await server.WaitRunTicks(2);

        await server.WaitAssertion(() =>
        {
            var action = actions.GetActions(slime)
                .Single(action => entities.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID == "ActionSlimeRegrowLimb");
            Assert.That(actions.TryPerformAction(slime, new RequestPerformActionEvent(entities.GetNetEntity(action.Owner))), Is.True);
        });

        await server.WaitRunTicks((int) Math.Ceiling(10 / timing.TickPeriod.TotalSeconds) + 10);

        await server.WaitAssertion(() =>
        {
            var head = body.GetBodyChildrenOfType(slime, BodyPartType.Head).Single().Id;
            Assert.That(head, Is.Not.EqualTo(oldHead));
            Assert.That(entities.GetComponent<MetaDataComponent>(head).EntityPrototype?.ID, Is.EqualTo("HeadSlime"));
            Assert.That(mobs.IsAlive(slime), Is.True);
        });

        await pair.CleanReturnAsync();
    }
}
