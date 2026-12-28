// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server._EinsteinEngines.Silicon.Charge;
using Content.Server._Reserve.IPC;
using Content.Server.Power.EntitySystems;
using Content.Shared.Construction.Components;
using Content.Shared.Power.Components;
using Content.Shared.Storage.Components;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Reserve.IPC;

public sealed class IPCAssemblyFrameTest : InteractionTest
{
    private static readonly string[] Parts =
    [
        "ChestIPC", "GroinIPC", "HeadIPC", "LeftArmIPC", "RightArmIPC",
        "LeftHandIPC", "RightHandIPC", "LeftLegIPC", "RightLegIPC", "LeftFootIPC",
        "RightFootIPC", "OrganIPCEyes", "OrganIPCPump",
    ];

    private static readonly string[] Layers =
    [
        "chest_m", "groin_m", "head_m", "l_arm", "r_arm", "l_hand", "r_hand",
        "l_leg", "r_leg", "l_foot", "r_foot",
    ];

    [TestCase("PowerCellSmall", 0.3f)]
    [TestCase("PowerCellHigh", 0.6f)]
    [TestCase("PowerCellHyper", 0f)]
    public async Task FrameShowsProgressAndPreservesInstalledBattery(string cellPrototype, float chargeFraction)
    {
        await SpawnTarget("IPCAssemblyFrame");
        var frame = STarget!.Value;
        var frames = Server.System<IPCAssemblyFrameSystem>();
        var appearance = Server.System<SharedAppearanceSystem>();
        var battery = Server.System<BatterySystem>();
        var silicon = Server.System<SiliconChargeSystem>();

        await Server.WaitAssertion(() =>
            Assert.That(frames.GetMissingParts(SEntMan.GetComponent<PartAssemblyComponent>(frame)), Has.Count.EqualTo(Parts.Length)));

        var expectedLayers = new List<string>();
        for (var i = 0; i < Parts.Length; i++)
        {
            await InteractUsing(Parts[i]);

            if (i < Layers.Length)
                expectedLayers.Add(Layers[i]);

            var inserted = i + 1;
            await Server.WaitAssertion(() =>
            {
                var missing = frames.GetMissingParts(SEntMan.GetComponent<PartAssemblyComponent>(frame));
                Assert.That(missing, Has.Count.EqualTo(Parts.Length - inserted));
                Assert.That(missing, Does.Not.Contain("IPCAssembly" + Parts[inserted - 1]));
                Assert.That(appearance.TryGetData<ShowLayerData>(frame, StorageMapVisuals.LayerChanged, out var shown), Is.True);
                Assert.That(shown!.QueuedEntities, Is.EquivalentTo(expectedLayers));
            });
        }

        await InteractUsing(Cable, 5);
        // Finalizing without a battery must not turn the frame into a chassis.
        await InteractUsing(Screw);
        AssertPrototype("IPCAssemblyFrame");

        var cell = SEntMan.GetEntity(await PlaceInHands(cellPrototype));
        float maxCharge = 0;
        float charge = 0;
        await Server.WaitAssertion(() =>
        {
            maxCharge = SEntMan.GetComponent<BatteryComponent>(cell).MaxCharge;
            battery.SetCharge(cell, maxCharge * chargeFraction);
            charge = battery.GetCharge(cell);
        });

        await Interact();
        await InteractUsing(Screw);
        AssertPrototype("MobIPCAssembled");
        var ipc = STarget!.Value;

        await Server.WaitAssertion(() =>
        {
            Assert.That(silicon.TryGetSiliconBattery(ipc, out var installed, out var batteryUid), Is.True);
            Assert.That(batteryUid, Is.EqualTo(cell));
            Assert.That(installed!.MaxCharge, Is.EqualTo(maxCharge));
            Assert.That(battery.GetCharge(cell), Is.EqualTo(charge).Within(0.01f));
            Assert.That(SEntMan.HasComponent<BatteryComponent>(ipc), Is.False);
        });
    }
}
