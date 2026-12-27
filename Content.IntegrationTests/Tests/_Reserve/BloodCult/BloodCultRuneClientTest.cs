// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Numerics;
using Content.Client._Reserve.BloodCult.NameSelector;
using Content.Client._Reserve.BloodCult.UI;
using Content.Client._Reserve.BloodCult.Spells.UI;
using Content.Client._Reserve.BloodCult.Runes.UI;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult.BloodRites;
using Content.Goobstation.Shared._Reserve.BloodCult.Spells;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes.Teleport;
using Content.Goobstation.Shared._Reserve.BloodCult.UI;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server._Reserve.BloodCult.Gamerule;
using Content.Server.Station.Systems;
using Content.Shared.Mind;
using Content.Shared.Actions;
using Content.Shared.FixedPoint;
using Content.Shared.DoAfter;
using Content.Shared.Station.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.BloodCult;

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodCultRuneClientTest : InteractionTest
{
    protected override string PlayerPrototype => "MobHuman";
    private EntityUid _rule;

    public override async Task Setup()
    {
        await base.Setup();
        await Server.WaitPost(() =>
        {
            var station = SEntMan.SpawnEntity(null, MapCoordinates.Nullspace);
            SEntMan.EnsureComponent<StationDataComponent>(station);
            SEntMan.System<StationSystem>().AddGridToStation(station, MapData.Grid.Owner);
            _rule = SEntMan.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            SEntMan.GetComponent<BloodCultRuleComponent>(_rule).Station = station;
            var mind = SEntMan.System<SharedMindSystem>();
            mind.TransferTo(mind.GetOrCreateMind(ServerSession.UserId), SPlayer);
            Assert.That(SEntMan.System<BloodCultRuleSystem>().Convert(_rule, SPlayer), Is.True);
        });
        await RunTicks(10);
    }

    [Test]
    public async Task RitualDaggerDrawsNamesAndErasesTeleportRune()
    {
        var dagger = await PlaceInHands("BloodCultRitualDagger");
        await UseInHand();
        await RunTicks(10);
        await Client.WaitAssertion(() =>
        {
            Assert.That(CUiSys.TryGetOpenUi<RuneDrawerBUI>(CEntMan.GetEntity(dagger), RuneDrawerBuiKey.Key, out _), Is.True);
        });
        await SelectFromMenu(RuneDrawerBuiKey.Key, new RuneDrawerSelectedMessage(new ProtoId<BloodRunePrototype>("CultRuneTeleport")), dagger);
        await Server.WaitAssertion(() =>
        {
            var unfinished = SEntMan.EntityQuery<CultRuneDrawingComponent>()
                .Single(c => c.Rune == new ProtoId<BloodRunePrototype>("CultRuneTeleport"));
            Target = SEntMan.GetNetEntity(unfinished.Owner);
            unfinished.TimeRemaining = TimeSpan.FromSeconds(2);
            TargetCoords = SEntMan.GetNetCoordinates(SEntMan.GetComponent<TransformComponent>(unfinished.Owner).Coordinates);
        });
        await Interact(awaitDoAfters: false);
        await RunTicks(15);
        await Server.WaitAssertion(() =>
        {
            var drawing = SEntMan.GetComponent<CultRuneDrawingComponent>(STarget!.Value);
            Assert.That(drawing.DrawingUser, Is.EqualTo(SPlayer));
            foreach (var id in SEntMan.GetComponent<DoAfterComponent>(SPlayer).DoAfters.Keys.ToArray())
                DoAfterSys.Cancel(SPlayer, id);
            Assert.That(drawing.DrawingUser, Is.Null);
            Assert.That(drawing.TimeRemaining, Is.InRange(TimeSpan.Zero, TimeSpan.FromSeconds(2)));
            Assert.That(drawing.TimeRemaining, Is.LessThan(TimeSpan.FromSeconds(2)));
        });
        await Interact();
        await RunTicks(15);
        await Server.WaitAssertion(() =>
        {
            var rune = SEntMan.EntityQuery<CultRuneTeleportComponent>().Single();
            Assert.That(SEntMan.System<BloodCultSystem>().GetRule(rune.Owner)?.Owner, Is.EqualTo(_rule));
            Target = SEntMan.GetNetEntity(rune.Owner);
        });
        await Client.WaitAssertion(() =>
        {
            Assert.That(CUiSys.TryGetOpenUi<NameSelectorBUI>(CTarget!.Value, NameSelectorUiKey.Key, out _), Is.True);
        });
        foreach (var invalid in new[] { "   ", "A\nB", new string('x', 65) })
        {
            await SelectFromMenu(NameSelectorUiKey.Key, new NameSelectedMessage(invalid), Target!.Value, close: false);
            await Server.WaitAssertion(() =>
                Assert.That(SEntMan.GetComponent<CultRuneTeleportComponent>(STarget!.Value).Name, Is.Empty));
        }

        await SelectFromMenu(NameSelectorUiKey.Key, new NameSelectedMessage(" Sanctuary "), Target!.Value);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.GetComponent<CultRuneTeleportComponent>(STarget!.Value).Name, Is.EqualTo("Sanctuary"));
        });
        var runeNet = Target!.Value;
        await Interact();
        await RunTicks(10);
        await Server.WaitAssertion(() => Assert.That(SEntMan.TryGetEntity(runeNet, out _), Is.False));
    }

    [TestCase("CultRuneUnfinishedLarge", 1, false)]
    [TestCase("CultRuneDimensionalRending", 1, false)]
    [TestCase("CultRuneDimensionalRending", 2, true)]
    public async Task SmallRuneRespectsLargeRuneFootprint(string existingPrototype, int offset, bool canDraw)
    {
        await Server.WaitAssertion(() =>
        {
            var coords = SEntMan.GetComponent<TransformComponent>(SPlayer).Coordinates;
            var position = Transform.WithEntityId(coords, MapData.Grid.Owner);
            var tile = MapSystem.GetTileRef(MapData.Grid, position);
            for (var x = -2; x <= 2; x++)
                for (var y = -2; y <= 2; y++)
                    MapSystem.SetTile(MapData.Grid.Owner, MapData.Grid.Comp, tile.GridIndices + new Vector2i(x, y), tile.Tile);
            var existing = SEntMan.SpawnEntity(existingPrototype, position.Offset(Vector2.UnitX * offset));
            SEntMan.System<BloodCultSystem>().SetCultRule(existing, _rule);
            if (existingPrototype == "CultRuneUnfinishedLarge")
                SEntMan.GetComponent<CultRuneDrawingComponent>(existing).Rune = "CultRuneDimensionalRending";
        });
        var dagger = await PlaceInHands("BloodCultRitualDagger");
        await UseInHand();
        await RunTicks(10);
        await SelectFromMenu(RuneDrawerBuiKey.Key, new RuneDrawerSelectedMessage(new ProtoId<BloodRunePrototype>("CultRuneEmpower")), dagger);
        await Server.WaitAssertion(() =>
        {
            var runes = SEntMan.System<CultRuneSystem>();
            var empower = ProtoMan.Index(new ProtoId<BloodRunePrototype>("CultRuneEmpower"));
            Assert.That(runes.GetRuneCount(_rule, empower), Is.EqualTo(canDraw ? 1 : 0), "A small rune must not be drawn over a three-tile rune, but may be drawn outside its footprint.");
        });
    }

    [Test]
    public async Task FinalRuneDrawingRequiresSacrificeAndConsumesRitualSiteOnCompletion()
    {
        var rending = new ProtoId<BloodRunePrototype>("CultRuneDimensionalRending");
        var dagger = await PlaceInHands("BloodCultRitualDagger");
        await Server.WaitAssertion(() =>
        {
            var position = Transform.WithEntityId(SEntMan.GetComponent<TransformComponent>(SPlayer).Coordinates, MapData.Grid.Owner);
            var tile = MapSystem.GetTileRef(MapData.Grid, position);
            for (var x = -2; x <= 2; x++)
                for (var y = -2; y <= 2; y++)
                    MapSystem.SetTile(MapData.Grid.Owner, MapData.Grid.Comp, tile.GridIndices + new Vector2i(x, y), tile.Tile);
            var rule = SEntMan.GetComponent<BloodCultRuleComponent>(_rule);
            SEntMan.System<BloodCultAreaSystem>().SelectAreas((_rule, rule));
            Assert.That(rule.RitualAreas, Has.Count.EqualTo(1));
            Assert.That(rule.TargetSacrificed, Is.False);
        });
        await RunTicks(10);
        await ChooseRending();
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.System<CultRuneSystem>().GetRuneCount(_rule, ProtoMan.Index(rending)), Is.Zero);
            var rule = SEntMan.GetComponent<BloodCultRuleComponent>(_rule);
            rule.TargetSacrificed = true;
            SEntMan.Dirty(_rule, rule);
        });
        await RunTicks(5);
        await ChooseRending();
        await Server.WaitAssertion(() =>
        {
            var drawing = SEntMan.EntityQuery<CultRuneDrawingComponent>().Single(c => c.Rune == rending);
            Target = SEntMan.GetNetEntity(drawing.Owner);
            TargetCoords = SEntMan.GetNetCoordinates(SEntMan.GetComponent<TransformComponent>(drawing.Owner).Coordinates);
            drawing.TimeRemaining = TimeSpan.FromSeconds(0.1);
            Assert.That(SEntMan.GetComponent<BloodCultRuleComponent>(_rule).RitualAreas, Has.Count.EqualTo(1));
        });
        await Interact();
        await RunTicks(10);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.System<CultRuneSystem>().GetRuneCount(_rule, ProtoMan.Index(rending)), Is.EqualTo(1));
            Assert.That(SEntMan.GetComponent<BloodCultRuleComponent>(_rule).RitualAreas, Is.Empty);
            Assert.That(SEntMan.EntityQuery<MetaDataComponent>().Any(x => x.EntityPrototype?.ID == rending.Id), Is.True);
        });

        async Task ChooseRending()
        {
            await UseInHand();
            await RunTicks(10);
            await SelectFromMenu(RuneDrawerBuiKey.Key, new RuneDrawerSelectedMessage(rending), dagger);
        }
    }

    [Test]
    public async Task BloodRitesOpensActualCraftingMenu()
    {
        var aura = await PlaceInHands("BloodRitesAura");
        await SpawnTarget("BloodOrb");
        await Server.WaitPost(() =>
        {
            var orb = STarget!.Value;
            var comp = SEntMan.GetComponent<BloodOrbComponent>(orb);
            comp.StoredBlood = FixedPoint2.New(50);
            SEntMan.Dirty(orb, comp);
        });
        await RunTicks(5);
        await Interact();
        await Server.WaitAssertion(() =>
            Assert.That(SEntMan.GetComponent<BloodRitesAuraComponent>(SEntMan.GetEntity(aura)).StoredBlood, Is.EqualTo(FixedPoint2.New(50))));
        // Extraction uses the aura's existing half-second use delay.
        await RunTicks(20);
        await UseInHand();
        await RunTicks(10);
        await Server.WaitAssertion(() => Assert.That(SUiSys.IsUiOpen(SEntMan.GetEntity(aura), BloodRitesUiKey.Key, SPlayer), Is.True));
        await Client.WaitAssertion(() =>
        {
            Assert.That(CUiSys.TryGetOpenUi<BloodRitesBUI>(CEntMan.GetEntity(aura), BloodRitesUiKey.Key, out _), Is.True);
        });
        await SelectFromMenu(BloodRitesUiKey.Key, new BloodRitesMessage("BloodOrb"), aura, close: false);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.TryGetEntity(aura, out _), Is.False);
            Assert.That(HandSys.EnumerateHeld(SPlayer).Any(uid => SEntMan.HasComponent<BloodOrbComponent>(uid)), Is.True);
        });
    }

    [Test]
    public async Task BloodRitesCraftedBarrageReplacesAuraInItsOwnHand()
    {
        var aura = await PlaceInHands("BloodRitesAura");
        await SpawnTarget("BloodOrb");
        await Server.WaitPost(() =>
        {
            var orb = STarget!.Value;
            var comp = SEntMan.GetComponent<BloodOrbComponent>(orb);
            comp.StoredBlood = FixedPoint2.New(500);
            SEntMan.Dirty(orb, comp);
        });
        await RunTicks(5);
        for (var i = 0; i < 10; i++)
        {
            await Interact();
            await RunTicks(20);
        }
        string? auraHand = null, fillerHand = null;
        await Server.WaitAssertion(() =>
        {
            var uid = SEntMan.GetEntity(aura);
            Assert.That(SEntMan.GetComponent<BloodRitesAuraComponent>(uid).StoredBlood, Is.EqualTo(FixedPoint2.New(500)));
            Assert.That(HandSys.IsHolding(SPlayer, uid, out auraHand), Is.True);
            var filler = SEntMan.SpawnEntity("Crowbar", SEntMan.GetComponent<TransformComponent>(SPlayer).Coordinates);
            Assert.That(HandSys.TryPickupAnyHand(SPlayer, filler), Is.True);
            Assert.That(HandSys.IsHolding(SPlayer, filler, out fillerHand), Is.True);
            HandSys.TrySetActiveHand(SPlayer, auraHand);
        });
        await RunTicks(10);
        await UseInHand();
        await RunTicks(10);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SUiSys.IsUiOpen(SEntMan.GetEntity(aura), BloodRitesUiKey.Key, SPlayer), Is.True);
            HandSys.TrySetActiveHand(SPlayer, fillerHand);
        });
        await RunTicks(10);
        await Client.WaitAssertion(() =>
            Assert.That(CUiSys.TryGetOpenUi<BloodRitesBUI>(CEntMan.GetEntity(aura), BloodRitesUiKey.Key, out _), Is.True));
        await SelectFromMenu(BloodRitesUiKey.Key, new BloodRitesMessage("BloodBoltBarrage"), aura, close: false);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.TryGetEntity(aura, out _), Is.False);
            var barrage = SEntMan.EntityQuery<MetaDataComponent>(true).Single(meta => meta.EntityPrototype?.ID == "BloodBoltBarrage").Owner;
            Assert.That(HandSys.IsHolding(SPlayer, barrage, out var hand), Is.True,
                "The crafted magical weapon must not appear on the floor when its source hand is free.");
            Assert.That(hand, Is.EqualTo(auraHand));
        });
    }

    [Test]
    public async Task SpellPreparationOpensActualClientMenu()
    {
        NetEntity netMind = default;
        await Server.WaitAssertion(() =>
        {
            var spells = SEntMan.System<BloodCultSystem>().GetSpells(SPlayer)!.Value;
            netMind = SEntMan.GetNetEntity(spells.Owner);
            var action = SEntMan.GetComponent<BloodCultistComponent>(SPlayer).SpellsMenuAction!.Value;
            Assert.That(SEntMan.System<SharedActionsSystem>().TryPerformAction(SPlayer,
                new RequestPerformActionEvent(SEntMan.GetNetEntity(action))), Is.True);
        });
        await RunTicks(10);
        await Client.WaitAssertion(() =>
        {
            Assert.That(CUiSys.TryGetOpenUi<CultSpellsBUI>(CEntMan.GetEntity(netMind), CultSpellsUiKey.Key, out _), Is.True);
        });
    }

    [Test]
    public async Task BarrierRuneCreatesAnchoredBarrierAndDaggerDispelsIt()
    {
        await Server.WaitAssertion(() =>
        {
            var pos = Transform.WithEntityId(SEntMan.GetComponent<TransformComponent>(SPlayer).Coordinates, MapData.Grid.Owner);
            var tile = MapSystem.GetTileRef(MapData.Grid, pos);
            MapSystem.SetTile(MapData.Grid.Owner, MapData.Grid.Comp, tile.GridIndices + new Vector2i(1, 0), tile.Tile);
            var rune = SEntMan.System<CultRuneSystem>().TrySpawnRune(SPlayer, pos.Offset(Vector2.UnitX), new ProtoId<BloodRunePrototype>("CultRuneBarrier"));
            Assert.That(rune, Is.Not.Null);
            Target = SEntMan.GetNetEntity(rune!.Value);
            TargetCoords = SEntMan.GetNetCoordinates(SEntMan.GetComponent<TransformComponent>(rune.Value).Coordinates);
        });
        await RunTicks(10);
        var runeNet = Target!.Value;
        await Activate();
        await RunTicks(10);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.TryGetEntity(runeNet, out _), Is.False);
            var barrier = SEntMan.EntityQuery<MetaDataComponent>().Single(x => x.EntityPrototype?.ID == "BloodCultBarrier");
            Assert.That(SEntMan.GetComponent<TransformComponent>(barrier.Owner).Anchored, Is.True);
            Target = SEntMan.GetNetEntity(barrier.Owner);
            TargetCoords = SEntMan.GetNetCoordinates(SEntMan.GetComponent<TransformComponent>(barrier.Owner).Coordinates);
        });
        var barrierNet = Target!.Value;
        await InteractUsing("BloodCultRitualDagger");
        await RunTicks(5);
        await Server.WaitAssertion(() => Assert.That(SEntMan.TryGetEntity(barrierNet, out _), Is.False));
    }

    private async Task SelectFromMenu(Enum key, BoundUserInterfaceMessage message, NetEntity entity, bool close = true)
    {
        Assert.That(TryGetBui(key, out var bui, entity), Is.True);
        await Client.WaitPost(() =>
        {
            bui!.SendPredictedMessage(message);
            if (close)
                bui.Close();
        });
        await RunTicks(15);
    }
}
