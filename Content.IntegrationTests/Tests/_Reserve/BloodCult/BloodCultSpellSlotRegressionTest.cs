// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Numerics;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes.Teleport;
using Content.Goobstation.Shared._Reserve.BloodCult.Spells;
using Content.Server._Reserve.BloodCult.Gamerule;
using Content.Shared.Actions;
using Content.Shared.Actions.Components;
using Content.Shared._Goobstation.Wizard.Teleport;
using Content.Shared.Mind;
using Content.Shared.DoAfter;
using Content.Shared.Mobs.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Reserve.BloodCult;

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodCultSpellSlotRegressionTest
{
    [Test]
    public async Task DaggerFreesPreparationSlotAndTeleportOnlyConsumesOnSuccess()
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
        var transform = server.System<SharedTransformSystem>();
        EntityUid user = default, mind = default, rule = default, rune = default, dagger = default, action = default;

        await server.WaitAssertion(() =>
        {
            rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            user = em.SpawnEntity("MobHuman", map.GridCoords);
            mind = minds.GetOrCreateMind(pair.Player!.UserId);
            minds.TransferTo(mind, user);
            Assert.That(rules.Convert(rule, user), Is.True);
            var spells = em.GetComponent<BloodCultSpellsComponent>(mind);
            spells.SpellCreationTime = TimeSpan.FromSeconds(0.1);
            // Keep body damage from repeated preparations out of this slot-lifecycle test.
            spells.SpellCreatingDamage = 0;
            Prepare("ActionBloodCultSummonRitualDagger");
        });
        await pair.RunTicksSync(15);
        await server.WaitAssertion(() =>
        {
            dagger = Spells().ActiveSpells.Single();
            var before = em.EntityQuery<MetaDataComponent>(true).Count(x => x.EntityPrototype?.ID == "BloodCultRitualDagger");
            Assert.That(actions.TryPerformAction(user, new RequestPerformActionEvent(em.GetNetEntity(dagger))), Is.True);
            Assert.That(em.EntityQuery<MetaDataComponent>(true).Count(x => x.EntityPrototype?.ID == "BloodCultRitualDagger"), Is.EqualTo(before + 1));
        });
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            Assert.That(em.EntityExists(dagger), Is.False);
            Assert.That(Spells().ActiveSpells, Is.Empty, "A successfully cast dagger must free the slot.");
            Prepare("ActionBloodCultTeleport");
        });
        await pair.RunTicksSync(15);
        await server.WaitAssertion(() =>
        {
            action = Spells().ActiveSpells.Single();
            Assert.That(em.GetComponent<MetaDataComponent>(action).EntityPrototype?.ID, Is.EqualTo("ActionBloodCultTeleport"));
            // A prepared spell belongs to the mind, not the current body.
            var replacement = em.SpawnEntity("MobHuman", map.GridCoords);
            em.EnsureComponent<ActionsContainerComponent>(replacement);
            minds.TransferTo(mind, replacement);
            Assert.That(Spells().ActiveSpells, Does.Contain(action));
            Assert.That(em.GetComponent<ActionComponent>(action).AttachedEntity, Is.EqualTo(replacement));
            minds.TransferTo(mind, user);
            Assert.That(em.GetComponent<ActionComponent>(action).AttachedEntity, Is.EqualTo(user));
        });
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            Assert.That(em.EntityExists(action), Is.True, "Mind transfer must not queue the spell for deletion.");
            server.System<SharedMapSystem>().SetTile(map.Grid.Owner, map.Grid.Comp, new Vector2i(6, 0), map.Tile.Tile);
            rune = em.SpawnEntity("CultRuneTeleport", map.GridCoords.Offset(new Vector2(6, 0)));
            cult.SetCultRule(rune, rule);
            em.GetComponent<CultRuneTeleportComponent>(rune).Name = "Test";
            StartTeleport();
            var pending = em.GetComponent<DoAfterComponent>(user).DoAfters;
            foreach (var id in pending.Keys.ToArray())
                server.System<SharedDoAfterSystem>().Cancel(user, id);
        });
        await pair.RunTicksSync(320);
        await server.WaitAssertion(() =>
        {
            Assert.That(em.EntityExists(action), Is.True);
            Assert.That(Spells().ActiveSpells, Does.Contain(action), "An interrupted teleport does not consume a spell.");
            transform.SetCoordinates(user, map.GridCoords);
            StartTeleport();
            // Deleting the selected rune while the teleport is being prepared must not consume the action.
            em.DeleteEntity(rune);
        });
        await pair.RunTicksSync(330);
        await server.WaitAssertion(() =>
        {
            Assert.That(Spells().ActiveSpells, Does.Contain(action));
            Assert.That(em.EntityExists(action), Is.True);
            Assert.That(em.GetComponent<TransformComponent>(user).Coordinates.TryDistance(em, map.GridCoords, out var distance), Is.True);
            Assert.That(distance, Is.LessThan(0.1f));
            rune = em.SpawnEntity("CultRuneTeleport", map.GridCoords.Offset(new Vector2(6, 0)));
            cult.SetCultRule(rune, rule);
            em.GetComponent<CultRuneTeleportComponent>(rune).Name = "Replacement";
            StartTeleport();
        });
        await pair.RunTicksSync(330);
        await server.WaitAssertion(() =>
        {
            Assert.That(em.GetComponent<TransformComponent>(user).Coordinates.TryDistance(em, em.GetComponent<TransformComponent>(rune).Coordinates, out var distance), Is.True);
            Assert.That(distance, Is.LessThan(0.1f));
            Assert.That(em.EntityExists(action), Is.False);
            Assert.That(Spells().ActiveSpells, Is.Empty);
            Prepare("ActionBloodCultSummonRitualDagger");
        });
        await pair.RunTicksSync(15);
        await server.WaitAssertion(() =>
        {
            Assert.That(Spells().ActiveSpells, Has.Count.EqualTo(1));
            // An external deletion must likewise free a prepared-slot entry.
            em.DeleteEntity(Spells().ActiveSpells.Single());
        });
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() => Assert.That(Spells().ActiveSpells, Is.Empty));
        await pair.CleanReturnAsync();

        BloodCultSpellsComponent Spells() => em.GetComponent<BloodCultSpellsComponent>(mind);

        void Prepare(string id)
        {
            var menu = em.GetComponent<BloodCultistComponent>(user).SpellsMenuAction!.Value;
            if (!ui.IsUiOpen(mind, CultSpellsUiKey.Key, user))
                Assert.That(actions.TryPerformAction(user, new RequestPerformActionEvent(em.GetNetEntity(menu))), Is.True);
            var index = Spells().AvailableActions.FindIndex(x => x.Id == id);
            Assert.That(index, Is.GreaterThanOrEqualTo(0));
            em.EventBus.RaiseLocalEvent(mind, new CultSpellSelectedMessage(index)
            {
                Actor = user,
                UiKey = CultSpellsUiKey.Key,
            }, true);
        }

        void StartTeleport()
        {
            Assert.That(actions.TryPerformAction(user, new RequestPerformActionEvent(em.GetNetEntity(action), em.GetNetEntity(user))), Is.True);
            Assert.That(ui.IsUiOpen(action, WizardTeleportUiKey.Key, user), Is.True);
            em.EventBus.RaiseLocalEvent(action, new WizardTeleportLocationSelectedMessage(em.GetNetEntity(rune), "Test", null)
            {
                Actor = user,
                UiKey = WizardTeleportUiKey.Key,
            }, true);
            Assert.That(ui.IsUiOpen(action, WizardTeleportUiKey.Key, user), Is.False);
        }
    }
}
