using System.Linq;
using Content.IntegrationTests.Tests.Helpers;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server.Power.Components;
using Content.Server.SurveillanceCamera;
using Content.Shared.DeviceNetwork.Components;
using Content.Shared.Inventory;
using Content.Shared.Speech;
using Content.Shared.Speech.Components;
using Content.Shared.StationAi;
using Content.Shared.SurveillanceCamera;
using Content.Shared.SurveillanceCamera.Components;
using Content.Shared.Tag;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Reserve;

public sealed class VeteranMantleBodycamTest : InteractionTest
{
    private const string Mantle = "ClothingNeckMantleVeteranSecurity";
    private const string Camera = "SurveillanceWirelessCameraBodySecurity";
    private const string Combined = "ClothingNeckMantleVeteranSecurityBodycam";

    public sealed class CameraSpeechListener : TestListenerSystem<SurveillanceCameraSpeechSendEvent>;

    [Test]
    public async Task CraftWearAndUseCamera()
    {
        var coords = SEntMan.GetCoordinates(TargetCoords);
        var mantle = await SpawnEntity(Mantle, coords);
        await CraftItem(Combined, shouldSucceed: false);
        await FindEntity(Combined, shouldSucceed: false);
        Assert.That(SEntMan.Deleted(mantle), Is.False);

        var camera = await SpawnEntity(Camera, coords);
        await CraftItem(Combined);
        var combined = await FindEntity(Combined);
        Assert.That(SEntMan.Deleted(mantle), Is.True);
        Assert.That(SEntMan.Deleted(camera), Is.True);
        await Server.WaitAssertion(() =>
        {
            if (HandSys.GetActiveItem((SPlayer, Hands)) == combined)
                Assert.That(HandSys.TryDrop((SPlayer, Hands), null, false, true), Is.True);
        });
        await RunTicks(5);
        await AssertEntityLookup((Combined, 1));
        await TestContext.Out.WriteLineAsync("PASS: recipe consumed exactly the two original items.");

        var wearerCoords = MapData.GridCoords.Offset(new System.Numerics.Vector2(3.5f, 0.5f));
        await SetTile(Plating, SEntMan.GetNetCoordinates(wearerCoords), MapData.Grid);
        var wearer = await SpawnEntity("MobHuman", coords);
        await Server.WaitAssertion(() =>
        {
            var inv = SEntMan.System<InventorySystem>();
            Assert.That(inv.TryEquip(wearer, combined, "neck"), Is.True);
            Transform.SetCoordinates(wearer, wearerCoords);
            Assert.That(SEntMan.GetComponent<TransformComponent>(combined).ParentUid, Is.EqualTo(wearer));
            Assert.That(SEntMan.GetComponent<StationAiVisionComponent>(wearer).Range, Is.EqualTo(4));
            var surveillance = SEntMan.GetComponent<SurveillanceCameraComponent>(combined);
            Assert.That(surveillance.Active && surveillance.Mobile, Is.True);
            Assert.That(SEntMan.GetComponent<DeviceNetworkComponent>(combined).ReceiveFrequencyId?.Id, Is.EqualTo("SurveillanceCameraSecurity"));
            Assert.That(SEntMan.GetComponent<SurveillanceCameraMicrophoneComponent>(combined).Enabled, Is.True);
            Assert.That(SEntMan.HasComponent<ActiveListenerComponent>(combined), Is.True);
            Assert.That(SEntMan.HasComponent<EyeComponent>(combined), Is.True);
        });
        await TestContext.Out.WriteLineAsync("PASS: normal neck slot, working inherited camera, AI vision and microphone.");

        // Use the real security router and monitor. Only power supply is bypassed,
        // like the stock dispenser tests, since this is an isolated test map.
        await SetTile(Plating, PlayerCoords, MapData.Grid);
        var router = await SpawnEntity("SurveillanceCameraRouterSecurity", SEntMan.GetCoordinates(PlayerCoords));
        var referenceCamera = await SpawnEntity(Camera, coords);
        await SpawnTarget("ComputerSurveillanceCameraMonitor");
        var monitor = STarget!.Value;
        await Server.WaitPost(() =>
        {
            SEntMan.GetComponent<ApcPowerReceiverComponent>(router).NeedsPower = false;
            SEntMan.GetComponent<ApcPowerReceiverComponent>(monitor).NeedsPower = false;
        });
        await RunTicks(30);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.GetComponent<SurveillanceCameraRouterComponent>(router).Active, Is.True);
            Assert.That(SUiSys.TryOpenUi(monitor, SurveillanceCameraMonitorUiKey.Key, SPlayer), Is.True);
            SEntMan.System<SurveillanceCameraMonitorSystem>().AfterOpenUserInterface(monitor, SPlayer);
        });
        await RunTicks(15);
        await SendBui(SurveillanceCameraMonitorUiKey.Key, new SurveillanceCameraRefreshSubnetsMessage());
        await RunTicks(30);
        var device = SEntMan.GetComponent<DeviceNetworkComponent>(combined);
        var monitorComp = SEntMan.GetComponent<SurveillanceCameraMonitorComponent>(monitor);
        var knownCameras = monitorComp.KnownMobileCameras;
        var subnets = monitorComp.KnownSubnets;
        var routes = SEntMan.GetComponent<SurveillanceCameraRouterComponent>(router).MonitorRoutes;
        foreach (var uid in new[] { router, monitor, combined, referenceCamera })
        {
            var net = SEntMan.GetComponent<DeviceNetworkComponent>(uid);
            var xf = SEntMan.GetComponent<TransformComponent>(uid);
            TestContext.Out.WriteLine($"Network diagnostic: {uid}, grid={xf.GridUid}, map={xf.MapID}, address={net.Address}, rx={net.ReceiveFrequency}, tx={net.TransmitFrequency}");
        }
        TestContext.Out.WriteLine($"Subnets: {string.Join(",", subnets.Keys)}; routes: {string.Join(",", routes)}; cameras: {string.Join(",", knownCameras.Keys)}");
        Assert.That(knownCameras.ContainsKey(SEntMan.GetComponent<DeviceNetworkComponent>(referenceCamera).Address), Is.True, "Stock bodycam must work as a control");
        Assert.That(knownCameras.ContainsKey(device.Address), Is.True, "Security router must discover the worn camera");
        await SendBui(SurveillanceCameraMonitorUiKey.Key, new SurveillanceCameraMonitorSwitchMessage(device.Address));
        await RunTicks(15);
        Assert.That(monitorComp.ActiveCamera, Is.EqualTo(combined));
        Assert.That(ServerSession.ViewSubscriptions.Contains(combined), Is.True);
        await TestContext.Out.WriteLineAsync("PASS: camera discovered and selected through actual router/monitor and client BUI.");

        await AssertPostFiresEvent<SurveillanceCameraSpeechSendEvent>(() =>
            SEntMan.EventBus.RaiseLocalEvent(combined, new ListenEvent("Mantle camera test", wearer)), monitor);
        Assert.That(GetEvents<SurveillanceCameraSpeechSendEvent>(monitor).Single().Message, Is.EqualTo("Mantle camera test"));
        await TestContext.Out.WriteLineAsync("PASS: microphone relayed speech to the active monitor.");

        await CloseBui(SurveillanceCameraMonitorUiKey.Key);
        await RunTicks(15);
        Assert.That(ServerSession.ViewSubscriptions.Contains(combined), Is.False);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.System<InventorySystem>().TryUnequip(wearer, "neck"), Is.True);
            Assert.That(SEntMan.HasComponent<StationAiVisionComponent>(wearer), Is.False);
        });
        await TestContext.Out.WriteLineAsync("PASS: closing monitor removes view subscription; removing mantle removes AI vision.");
    }
}
