// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server.Body.Systems;
using Content.Server._EinsteinEngines.Silicon.Charge;
using Content.Server.Ghost.Roles;
using Content.Server.Ghost.Roles.Components;
using Content.Server._Reserve.IPC;
using Content.Shared._Reserve.Mobs;
using Content.Shared.Actions;
using Content.Shared.Construction.Components;
using Content.Shared.Mind;
using Content.Shared.Mobs.Systems;
using Content.Shared.Power.Components;
using Content.Shared.Silicons.Borgs.Components;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Reserve.IPC;

public sealed class IPCAssemblyTest : InteractionTest
{
    private static readonly string[] Parts =
    [
        "ChestIPC", "GroinIPC", "HeadIPC", "LeftArmIPC", "RightArmIPC",
        "LeftHandIPC", "RightHandIPC", "LeftLegIPC", "RightLegIPC", "LeftFootIPC",
        "RightFootIPC", "OrganIPCEyes", "OrganIPCPump",
    ];

    [TestCase(0)] // unactivated brain
    [TestCase(1)] // searching brain
    [TestCase(2)] // occupied brain
    public async Task AssembleAndInstallPositronicBrain(int brainState)
    {
        await SpawnTarget("IPCAssemblyFrame");
        var frame = STarget!.Value;
        var body = Server.System<BodySystem>();
        var states = Server.System<MobStateSystem>();
        var minds = Server.System<SharedMindSystem>();
        var parts = new List<EntityUid>();

        // Wrong pieces cannot count toward assembly.
        await InteractUsing("LeftArmBorg");
        await Server.WaitAssertion(() =>
            Assert.That(SEntMan.GetComponent<PartAssemblyComponent>(frame).PartsContainer.ContainedEntities, Is.Empty));

        foreach (var prototype in Parts)
        {
            var net = await PlaceInHands(prototype);
            parts.Add(SEntMan.GetEntity(net));
            await Interact();
        }

        await InteractUsing(Cable, 5);
        await InteractUsing("PowerCellHigh");
        await InteractUsing(Screw);
        AssertPrototype("MobIPCAssembled");
        var ipc = STarget!.Value;

        await Server.WaitAssertion(() =>
        {
            Assert.That(states.IsDead(ipc), Is.True);
            Assert.That(body.GetBodyChildren(ipc).Select(part => part.Id),
                Is.EquivalentTo(parts.Take(11)));
            Assert.That(body.GetBodyOrgans(ipc).Select(organ => organ.Id),
                Is.EquivalentTo(parts.Skip(11)));
            Assert.That(body.TryGetBodyOrganEntityComps<BorgBrainComponent>((ipc, null), out _), Is.False);
        });

        var brain = await PlaceInHands("PositronicBrain");
        var brainUid = SEntMan.GetEntity(brain);
        EntityUid mindId = default;
        await Server.WaitAssertion(() =>
        {
            if (brainState == 1)
            {
                var roles = Server.System<ToggleableGhostRoleSystem>();
                roles.TryActivate(brainUid, SEntMan.GetComponent<ToggleableGhostRoleComponent>(brainUid), SPlayer);
                Assert.That(SEntMan.HasComponent<GhostTakeoverAvailableComponent>(brainUid), Is.True);
            }
            else if (brainState == 2)
            {
                mindId = minds.CreateMind(null, "Assembly tester").Owner;
                minds.TransferTo(mindId, brainUid);
            }
        });

        await Interact();

        if (brainState != 2)
        {
            await Server.WaitAssertion(() =>
            {
                Assert.That(SEntMan.HasComponent<GhostRoleComponent>(brainUid), Is.True);
                Assert.That(SEntMan.HasComponent<GhostTakeoverAvailableComponent>(brainUid), Is.True);
                Assert.That(body.TryGetBodyOrganEntityComps<BorgBrainComponent>((ipc, null), out var installed), Is.True);
                Assert.That(installed!.Single().Owner, Is.EqualTo(brainUid));
                Assert.That(minds.TryGetMind(ipc, out _, out _), Is.False);
                mindId = minds.CreateMind(null, "Assembly tester").Owner;
                minds.TransferTo(mindId, brainUid);
            });
            await RunTicks(5);
        }
        await Server.WaitAssertion(() =>
        {
            Assert.That(body.TryGetBodyOrganEntityComps<BorgBrainComponent>((ipc, null), out var brains), Is.True);
            Assert.That(brains!.Single().Owner, Is.EqualTo(brainUid));
            Assert.That(minds.TryGetMind(ipc, out var actualMind, out _), Is.True);
            Assert.That(actualMind, Is.EqualTo(mindId));
            Assert.That(SEntMan.HasComponent<IPCAssembledBodyComponent>(ipc), Is.True);
            Assert.That(states.IsDead(ipc), Is.True);
            var action = SEntMan.GetComponent<IpcSelfRestartComponent>(ipc).ActionEntity;
            Assert.That(action, Is.Not.Null);
            var actions = Server.System<SharedActionsSystem>();
            Assert.That(actions.TryPerformAction(ipc, new RequestPerformActionEvent(SEntMan.GetNetEntity(action!.Value))), Is.True);
            Assert.That(states.IsDead(ipc), Is.True);
        });
        await RunTicks(300);
        await Server.WaitAssertion(() =>
        {
            Assert.That(states.IsAlive(ipc), Is.True);
            Assert.That(SEntMan.HasComponent<IPCAssembledBodyComponent>(ipc), Is.False);
            var name = SEntMan.GetComponent<MetaDataComponent>(ipc).EntityName;
            Assert.That(name, Does.Contain("-"));
            Assert.That(minds.TryGetMind(ipc, out _, out var occupant), Is.True);
            Assert.That(occupant!.CharacterName, Is.EqualTo(name));
        });
    }

    [Test]
    public async Task DirectlySpawnedChassisHasAnatomyWithoutBrainOrBattery()
    {
        await SpawnTarget("MobIPCAssembled");
        var ipc = STarget!.Value;
        var body = Server.System<BodySystem>();
        var states = Server.System<MobStateSystem>();
        var silicon = Server.System<SiliconChargeSystem>();

        await Server.WaitAssertion(() =>
        {
            Assert.That(states.IsDead(ipc), Is.True);
            Assert.That(body.TryGetRootPart(ipc, out _), Is.True);
            Assert.That(body.GetBodyChildren(ipc).Count(), Is.EqualTo(11));
            Assert.That(body.GetBodyOrgans(ipc).Count(), Is.EqualTo(2));
            Assert.That(body.TryGetBodyOrganEntityComps<BorgBrainComponent>((ipc, null), out _), Is.False);
            Assert.That(SEntMan.HasComponent<BatteryComponent>(ipc), Is.False);
            Assert.That(silicon.TryGetSiliconBattery(ipc, out _, out _), Is.False);
        });
    }

    [Test]
    public async Task FilledTorsoAndDuplicatePartsAreRejected()
    {
        await SpawnTarget("IPCAssemblyFrame");
        var frame = STarget!.Value;
        var body = Server.System<BodySystem>();
        var chest = SEntMan.GetEntity(await PlaceInHands("ChestIPC"));
        var brain = SEntMan.GetEntity(await Spawn("PositronicBrain"));

        await Server.WaitAssertion(() => Assert.That(body.InsertOrgan(chest, brain, "posbrain"), Is.True));
        await Interact();
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.GetComponent<PartAssemblyComponent>(frame).PartsContainer.ContainedEntities, Is.Empty);
            Assert.That(body.GetPartOrgans(chest).Single().Id, Is.EqualTo(brain));
            Assert.That(body.RemoveOrgan(brain), Is.True);
        });

        await Interact();
        await Server.WaitAssertion(() =>
            Assert.That(SEntMan.GetComponent<PartAssemblyComponent>(frame).PartsContainer.ContainedEntities,
                Is.EquivalentTo(new[] { chest })));

        await InteractUsing("ChestIPC");
        await Server.WaitAssertion(() =>
            Assert.That(SEntMan.GetComponent<PartAssemblyComponent>(frame).PartsContainer.ContainedEntities,
                Is.EquivalentTo(new[] { chest })));
    }
}
