// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Numerics;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.Pylon;
using Content.Goobstation.Shared._Reserve.BloodCult.TimedFactory;
using Content.Server._Reserve.BloodCult.Gamerule;
using Content.Shared._White.RadialSelector;
using Content.Shared.Interaction;
using Content.Shared.Doors;
using Content.Shared.Doors.Systems;
using Robust.Shared.Physics.Components;
using Content.Shared.Mind;
using Content.Shared.UserInterface;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._Reserve.BloodCult;

[TestFixture]
[Category("GameRuleTests")]
public sealed class BloodCultStructureTest
{
    [TestPrototypes]
    private const string Prototypes = """
- type: entity
  id: BloodCultTestQuickAltar
  parent: CultFactoryAltar
  components:
  - type: TimedFactory
    cooldown: 0.2
""";

    [Test]
    public async Task PylonRequiresAnchorAndClearsLightOnUnanchor()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, DummyTicker = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var transform = server.System<SharedTransformSystem>();
        var appearance = server.System<SharedAppearanceSystem>();

        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var user = em.SpawnEntity("MobHuman", map.GridCoords);
            minds.TransferTo(minds.CreateMind(null, "Pylon tester"), user);
            Assert.That(rules.Convert(rule, user), Is.True);
            var stranger = em.SpawnEntity("MobHuman", map.GridCoords);
            var pylon = em.SpawnEntity("CultPylon", map.GridCoords);
            var light = em.GetComponent<Robust.Server.GameObjects.PointLightComponent>(pylon);
            Assert.That(light.Enabled, Is.False);
            Assert.That(em.HasComponent<ActivePylonComponent>(pylon), Is.False);
            if (em.GetComponent<TransformComponent>(pylon).Anchored)
                Assert.That(transform.Unanchor(pylon), Is.False);

            Click(user);
            Assert.That(em.HasComponent<ActivePylonComponent>(pylon), Is.False);
            Assert.That(transform.AnchorEntity(pylon), Is.True);
            Click(stranger);
            Assert.That(em.HasComponent<ActivePylonComponent>(pylon), Is.False);
            Click(user);
            Assert.That(em.HasComponent<ActivePylonComponent>(pylon), Is.True);
            Assert.That(light.Enabled, Is.True);
            Click(user);
            Assert.That(em.HasComponent<ActivePylonComponent>(pylon), Is.False);
            Assert.That(light.Enabled, Is.False);
            Click(user);
            Assert.That(light.Enabled, Is.True);
            Assert.That(transform.Unanchor(pylon), Is.False);
            Assert.That(em.HasComponent<ActivePylonComponent>(pylon), Is.False);
            Assert.That(light.Enabled, Is.False);
            Assert.That(appearance.TryGetData(pylon, PylonVisuals.Activated, out bool active), Is.True);
            Assert.That(active, Is.False);

            void Click(EntityUid actor)
            {
                var ev = new InteractHandEvent(actor, pylon);
                em.EventBus.RaiseLocalEvent(pylon, ev);
                Assert.That(ev.Handled, Is.True);
            }
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task FactoryRechecksRoleRangeAndCooldownBeforeCreatingItem()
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
        var transform = server.System<SharedTransformSystem>();
        var ui = server.System<SharedUserInterfaceSystem>();
        EntityUid factory = default, user = default, stranger = default;
        var sessions = await server.AddBloodCultTestPlayers(1);

        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            user = em.SpawnEntity("MobHuman", map.GridCoords);
            minds.TransferTo(minds.GetOrCreateMind(pair.Player!.UserId), user);
            Assert.That(rules.Convert(rule, user), Is.True);
            stranger = em.SpawnEntity("MobHuman", map.GridCoords);
            minds.TransferTo(minds.CreateMind(sessions[0].UserId, "Factory outsider"), stranger);
            factory = em.SpawnEntity("BloodCultTestQuickAltar", map.GridCoords);
            // A mere component is not a valid cult role.
            cult.SetCultRule(stranger, rule);
            Assert.That(OpenAttempt(user), Is.False);
            Assert.That(OpenAttempt(stranger), Is.False);
        });
        await pair.RunTicksSync(30);
        await server.WaitAssertion(() =>
        {
            Assert.That(OpenAttempt(user), Is.True);
            Assert.That(OpenAttempt(stranger), Is.False);
            var before = CountProducts();
            Select(user, "ConstructShell");
            Assert.That(CountProducts(), Is.EqualTo(before));
            em.EventBus.RaiseLocalEvent(factory, new BeforeActivatableUIOpenEvent(user));
            Assert.That(ui.TryGetUiState<RadialSelectorState>(factory, RadialSelectorUiKey.Key, out var state), Is.True);
            Assert.That(state!.Entries.Any(e => e.Prototype == "ConstructShell"), Is.True);
            ui.OpenUi(factory, RadialSelectorUiKey.Key, user);
            ui.OpenUi(factory, RadialSelectorUiKey.Key, stranger);
            Select(stranger, "ConstructShell");
            Assert.That(CountProducts(), Is.EqualTo(before));
            transform.SetCoordinates(user, map.GridCoords.Offset(new Vector2(8, 0)));
            Select(user, "ConstructShell");
            Assert.That(CountProducts(), Is.EqualTo(before));
            transform.SetCoordinates(user, map.GridCoords);
            Select(user, "MobHuman");
            Assert.That(CountProducts(), Is.EqualTo(before));
            Select(user, "ConstructShell");
            Assert.That(CountProducts(), Is.EqualTo(before + 1));
            Assert.That(ui.IsUiOpen(factory, RadialSelectorUiKey.Key, user), Is.False);
            Assert.That(OpenAttempt(user), Is.False);
            Select(user, "ConstructShell");
            Assert.That(CountProducts(), Is.EqualTo(before + 1));
        });
        foreach (var session in sessions)
            await server.RemoveDummySession(session);
        await pair.CleanReturnAsync();

        bool OpenAttempt(EntityUid actor)
        {
            var ev = new ActivatableUIOpenAttemptEvent(actor, true);
            em.EventBus.RaiseLocalEvent(factory, ev);
            return !ev.Cancelled;
        }

        void Select(EntityUid actor, string prototype)
        {
            em.EventBus.RaiseLocalEvent(factory, new RadialSelectorSelectedMessage(prototype)
            {
                Actor = actor,
                UiKey = RadialSelectorUiKey.Key,
            }, true);
        }

        int CountProducts()
            => em.EntityQuery<MetaDataComponent>(true).Count(x => x.EntityPrototype?.ID == "ConstructShell");
    }

    [Test]
    public async Task RunedDoorConsumesRepelledHandInteractionWithoutInvalidImpulse()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true, Dirty = true, DummyTicker = true,
        });
        var server = pair.Server;
        var em = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<BloodCultRuleSystem>();
        var doors = server.System<SharedDoorSystem>();

        await server.WaitAssertion(() =>
        {
            var rule = em.SpawnEntity("BloodCult", MapCoordinates.Nullspace);
            var member = em.SpawnEntity("MobHuman", map.GridCoords);
            minds.TransferTo(minds.CreateMind(null, "Door tester"), member);
            Assert.That(rules.Convert(rule, member), Is.True);
            var outsider = em.SpawnEntity("MobHuman", map.GridCoords);
            var door = em.SpawnEntity("CultDoor", map.GridCoords);
            var rejected = new InteractHandEvent(outsider, door);
            em.EventBus.RaiseLocalEvent(door, rejected);
            Assert.That(rejected.Handled, Is.True, "Repelled interaction must not trigger the fallback Activate path");
            var velocity = em.GetComponent<PhysicsComponent>(outsider).LinearVelocity;
            Assert.That(float.IsFinite(velocity.X) && float.IsFinite(velocity.Y), Is.True);
            Assert.That(doors.CanOpen(door, user: outsider), Is.False);
            var allowed = new InteractHandEvent(member, door);
            em.EventBus.RaiseLocalEvent(door, allowed);
            Assert.That(allowed.Handled, Is.False, "Cultists must retain ordinary door activation");
            Assert.That(doors.CanOpen(door, user: member), Is.True);
        });
        await pair.CleanReturnAsync();
    }
}
