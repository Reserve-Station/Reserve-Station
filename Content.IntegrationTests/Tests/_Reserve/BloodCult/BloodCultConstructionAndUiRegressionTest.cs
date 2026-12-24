// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Client._White.RadialSelector;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.TimedFactory;
using Content.Goobstation.Shared._Reserve.BloodCult.Constructs.SoulShard;
using Content.Shared.Containers.ItemSlots;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server._Reserve.BloodCult.Gamerule;
using Content.Server.Construction.Components;
using Content.Shared._White.RadialSelector;
using Content.Shared.Mind;
using Content.Shared.UserInterface;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._Reserve.BloodCult;

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodCultConstructionAndUiRegressionTest : InteractionTest
{
    [TestPrototypes]
    private const string TestFactories = """
- type: entity
  id: BloodCultTestAltarUi
  parent: CultFactoryAltar
  components:
  - type: TimedFactory
    cooldown: 0.1
- type: entity
  id: BloodCultTestForgeUi
  parent: CultFactoryForge
  components:
  - type: TimedFactory
    cooldown: 0.1
- type: entity
  id: BloodCultTestArchivesUi
  parent: CultFactoryArchives
  components:
  - type: TimedFactory
    cooldown: 0.1
""";

    protected override string PlayerPrototype => "MobHuman";

    public override async Task Setup()
    {
        await base.Setup();
        await Server.WaitPost(() =>
        {
            var mind = SEntMan.System<SharedMindSystem>();
            mind.TransferTo(mind.GetOrCreateMind(ServerSession.UserId), SPlayer);
            var rule = SEntMan.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            Assert.That(SEntMan.System<BloodCultRuleSystem>().Convert(rule, SPlayer), Is.True);
        });
        await RunTicks(5);
    }

    [Test]
    public async Task RunedMetalFinishesAnchoredWall()
    {
        await StartConstruction("CultGirder");
        await InteractUsing("RunedMetal1");
        AssertPrototype("CultGirder");
        AssertAnchored();
        await InteractUsing("RunedMetal1");
        AssertPrototype("WallCultConstructed");
        AssertAnchored();
        Assert.That(SEntMan.GetComponent<ConstructionComponent>(STarget!.Value).Node, Is.EqualTo("wall"));
        ClientAssertPrototype("WallCultConstructed");
    }

    [Test]
    public async Task RemovingFactoryWhileChoosingProductClosesMenu()
    {
        await SpawnTarget("BloodCultTestAltarUi");
        await RunTicks(15);
        await Interact();
        await RunTicks(10);
        var shellCount = 0;
        await Server.WaitAssertion(() =>
        {
            shellCount = SEntMan.EntityQuery<MetaDataComponent>().Count(x => x.EntityPrototype?.ID == "ConstructShell");
            Assert.That(SUiSys.IsUiOpen(STarget!.Value, RadialSelectorUiKey.Key, SPlayer), Is.True);
        });
        var removed = Target!.Value;
        await Delete(STarget!.Value);
        await RunTicks(10);
        await Client.WaitAssertion(() => Assert.That(CEntMan.TryGetEntity(removed, out _), Is.False));
        await Server.WaitAssertion(() =>
            Assert.That(SEntMan.EntityQuery<MetaDataComponent>().Count(x => x.EntityPrototype?.ID == "ConstructShell"), Is.EqualTo(shellCount)));
    }

    [TestCase("BloodCultTestAltarUi", "ConstructShell")]
    [TestCase("BloodCultTestForgeUi", "MirrorShieldCult")]
    [TestCase("BloodCultTestArchivesUi", "VeilShifter")]
    public async Task CultFactoryOpensActualClientMenu(string prototype, string product)
    {
        await SpawnTarget(prototype);
        await RunTicks(15);
        await Interact();
        await RunTicks(10);
        await Client.WaitAssertion(() =>
        {
            Assert.That(CUiSys.TryGetOpenUi<AttachedRadialSelectorMenuBUI>(CTarget!.Value, RadialSelectorUiKey.Key, out _),
                Is.True, "The client must construct the live radial menu, not merely have a server UI state.");
        });
        // Match the predicted request made by the actual radial menu button.
        Assert.That(TryGetBui(RadialSelectorUiKey.Key, out var bui), Is.True);
        var before = 0;
        await Server.WaitAssertion(() => before = SEntMan.EntityQuery<MetaDataComponent>().Count(x => x.EntityPrototype?.ID == product));
        await Client.WaitPost(() => bui!.SendPredictedMessage(new RadialSelectorSelectedMessage(product)));
        await RunTicks(15);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.EntityQuery<MetaDataComponent>().Count(x => x.EntityPrototype?.ID == product), Is.EqualTo(before + 1));
            Assert.That(SUiSys.IsUiOpen(STarget!.Value, RadialSelectorUiKey.Key, SPlayer), Is.False);
        });
    }
}

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodCultClientShellRegressionTest
{
    [Test]
    public async Task SoulShardOpensActualConstructSelectionClientMenuAndTransforms()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, InLobby = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var shards = server.System<SoulShardSystem>();
        var slots = server.System<ItemSlotsSystem>();
        NetEntity netShell = default;
        NetEntity netConstruct = default;
        EntityUid rule = default;

        await server.WaitAssertion(() =>
        {
            rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var shard = shards.SpawnShard(map.GridCoords, rule);
            var mind = minds.GetOrCreateMind(pair.Player!.UserId);
            minds.TransferTo(mind, shard);
            var outsider = em.SpawnEntity("MobHuman", map.GridCoords);
            var shell = em.SpawnEntity("ConstructShell", map.GridCoords);
            netShell = em.GetNetEntity(shell);
            Assert.That(slots.TryInsert(shell, "Shard", shard, outsider), Is.True);
        });

        await pair.RunTicksSync(15);
        await pair.Client.WaitAssertion(() =>
        {
            var shell = pair.Client.EntMan.GetEntity(netShell);
            Assert.That(pair.Client.System<SharedUserInterfaceSystem>().TryGetOpenUi<AttachedRadialSelectorMenuBUI>(
                shell, RadialSelectorUiKey.Key, out var bui), Is.True);
            bui!.SendPredictedMessage(new RadialSelectorSelectedMessage("ConstructJuggernaut"));
        });
        await pair.RunTicksSync(30);
        await server.WaitAssertion(() =>
        {
            var construct = pair.Player!.AttachedEntity!.Value;
            Assert.That(em.GetComponent<MetaDataComponent>(construct).EntityPrototype?.ID, Is.EqualTo("ConstructJuggernaut"));
            Assert.That(em.System<BloodCultSystem>().GetRule(construct)?.Owner, Is.EqualTo(rule));
            Assert.That(em.TryGetEntity(netShell, out _), Is.False);
            netConstruct = em.GetNetEntity(construct);
        });
        await pair.Client.WaitAssertion(() =>
        {
            var construct = pair.Client.EntMan.GetEntity(netConstruct);
            Assert.That(pair.Client.EntMan.GetComponent<MetaDataComponent>(construct).EntityPrototype?.ID, Is.EqualTo("ConstructJuggernaut"));
        });
        await pair.CleanReturnAsync();
    }
}
