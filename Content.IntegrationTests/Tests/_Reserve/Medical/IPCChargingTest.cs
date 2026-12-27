using Content.Server.Atmos.Components;
using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Shared._EinsteinEngines.Silicon.Death;
using Content.Shared._Shitmed.Body.Components;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Mind;
using Content.Shared.Power.EntitySystems;
using Content.Shared.PowerCell;
using Content.Shared.Storage.Components;
using Content.Shared.Storage.EntitySystems;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class IPCChargingTest
{
    [TestCase(false)]
    [TestCase(true)]
    public async Task DepletedIPCChargesInBorgCharger(bool replaceCell)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await pair.CreateTestMap();
        var battery = entities.System<BatterySystem>();
        var power = entities.System<PowerCellSystem>();
        var storage = entities.System<SharedEntityStorageSystem>();
        var slots = entities.System<ItemSlotsSystem>();
        EntityUid charger = default, ipc = default, cell = default;

        await server.WaitAssertion(() =>
        {
            charger = entities.SpawnAttachedTo("BorgCharger", map.GridCoords);
            entities.GetComponent<ApcPowerReceiverComponent>(charger).NeedsPower = false;
            storage.OpenStorage(charger);
            ipc = entities.SpawnAttachedTo("MobIPC", map.GridCoords);
            entities.EnsureComponent<BreathingImmunityComponent>(ipc);
            entities.EnsureComponent<PressureImmunityComponent>(ipc);
            var minds = entities.System<SharedMindSystem>();
            minds.TransferTo(minds.CreateMind(null, "IPC charger test"), ipc);
            if (replaceCell)
            {
                Assert.That(slots.TryGetSlot(ipc, "surgical_battery", out var slot), Is.True);
                slots.SetLock(ipc, slot!, false);
                Assert.That(slots.TryEject(ipc, "surgical_battery", null, out var oldCell), Is.True);
                entities.DeleteEntity(oldCell!.Value);
                var replacement = entities.SpawnAttachedTo("PowerCellHyper", map.GridCoords);
                Assert.That(slots.TryInsert(ipc, "surgical_battery", replacement, null), Is.True);
                slots.SetLock(ipc, slot!, true);
            }
            Assert.That(power.TryGetBatteryFromSlot(ipc, out var installed), Is.True);
            cell = installed!.Value.Owner;
        });
        await server.WaitRunTicks(75);
        await server.WaitAssertion(() =>
        {
            battery.SetCharge(cell, 0);
        });

        await server.WaitRunTicks(75);
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.GetComponent<SiliconDownOnDeadComponent>(ipc).Dead, Is.True);
            Assert.That(entities.System<SharedPowerReceiverSystem>().IsPowered(charger), Is.True);
            storage.CloseStorage(charger);
            Assert.That(entities.GetComponent<EntityStorageComponent>(charger).Contents.ContainedEntities,
                Does.Contain(ipc), "A depleted IPC must be admitted by the normal charging station.");
        });

        await server.WaitRunTicks(600);
        await server.WaitAssertion(() =>
        {
            Assert.That(battery.GetCharge(cell), Is.GreaterThan(0f));
            Assert.That(entities.GetComponent<SiliconDownOnDeadComponent>(ipc).Dead, Is.False);
            storage.OpenStorage(charger);
            Assert.That(entities.GetComponent<EntityStorageComponent>(charger).Contents.ContainedEntities,
                Does.Not.Contain(ipc));
        });
        await pair.CleanReturnAsync();
    }
}
