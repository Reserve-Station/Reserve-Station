// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server._EinsteinEngines.Silicon.Charge;
using Content.Server._EinsteinEngines.Silicon.DeadStartupButton;
using Content.Server._Reserve.Mobs;
using Content.Server._Shitmed.DelayedDeath;
using Content.Server.Body.Systems;
using Content.Server.Power.EntitySystems;
using Content.Server.Temperature.Systems;
using Content.Shared._Reserve.Mobs;
using Content.Shared._Shitmed.Body.Organ;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Systems;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Temperature.Components;

namespace Content.IntegrationTests.Tests._Reserve.IPC;

[TestFixture]
public sealed class IpcCoolingTest
{
    [TestCase(false)]
    [TestCase(true)]
    public async Task PumpLossSlowsAndHeatsWithoutDelayedDeath(bool destroy)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await pair.CreateTestMap();
        var body = server.System<BodySystem>();
        var cooling = server.System<IpcCoolingSystem>();
        var temperature = server.System<TemperatureSystem>();
        var states = server.System<MobStateSystem>();
        var trauma = server.System<TraumaSystem>();
        var startup = server.System<DeadStartupButtonSystem>();
        var silicon = server.System<SiliconChargeSystem>();
        var battery = server.System<BatterySystem>();

        await server.WaitAssertion(() =>
        {
            var ipc = entities.SpawnAtPosition("MobIPC", map.GridCoords);
            var coolingComp = entities.GetComponent<IpcCoolingComponent>(ipc);
            var temp = entities.GetComponent<TemperatureComponent>(ipc);
            temperature.ForceChangeTemperature(ipc, 310.15f, temp);

            Assert.That(body.TryGetBodyOrganEntityComps<IpcCoolantPumpComponent>(ipc, out var pumps), Is.True);
            var pump = pumps!.Single();
            cooling.Update(1f);
            Assert.That(coolingComp.SpeedMultiplier, Is.EqualTo(1f));
            Assert.That(temp.CurrentTemperature, Is.EqualTo(310.15f).Within(0.01f));

            if (destroy)
                Assert.That(trauma.TrySetOrganDamageModifier(pump.Owner, pump.Comp2.IntegrityCap, ipc, "pump-destruction-test"), Is.True);
            else
                Assert.That(body.RemoveOrgan(pump.Owner), Is.True);

            Assert.That(body.TryGetBodyOrganEntityComps<IpcCoolantPumpComponent>(ipc, out _), Is.False);
            Assert.That(entities.HasComponent<DelayedDeathComponent>(ipc), Is.False);

            cooling.Update(1f);
            Assert.That(coolingComp.SpeedMultiplier, Is.InRange(0.98f, 0.99f));
            Assert.That(temp.CurrentTemperature, Is.GreaterThan(310.15f));
            for (var i = 1; i < 60; i++)
                cooling.Update(1f);

            Assert.That(coolingComp.SpeedMultiplier, Is.EqualTo(0.9f).Within(0.001f));
            Assert.That(temp.CurrentTemperature, Is.InRange(320f, 450f));
            Assert.That(states.IsAlive(ipc), Is.True);
            Assert.That(entities.HasComponent<DelayedDeathComponent>(ipc), Is.False);

            // The common restart check must not require the coolant pump.
            states.ChangeMobState(ipc, MobState.Dead);
            Assert.That(startup.CanRestart(ipc), Is.True);
            var shutdownTemp = temp.CurrentTemperature;
            cooling.Update(1f);
            Assert.That(temp.CurrentTemperature, Is.EqualTo(shutdownTemp));
            states.ChangeMobState(ipc, MobState.Alive);

            Assert.That(silicon.TryGetSiliconBattery(ipc, out var chargeComponent, out var cell), Is.True);
            battery.SetCharge(cell!.Value, 0f);
            cooling.Update(1f);
            Assert.That(temp.CurrentTemperature, Is.EqualTo(shutdownTemp));
            battery.SetCharge(cell.Value, chargeComponent!.MaxCharge);

            for (var i = 0; i < 100; i++)
                cooling.Update(1f);

            Assert.That(coolingComp.SpeedMultiplier, Is.EqualTo(0.9f).Within(0.001f));
            Assert.That(temp.CurrentTemperature, Is.GreaterThan(450f));
            var hot = temp.CurrentTemperature;
            Assert.That(body.TryGetRootPart(ipc, out var root), Is.True);
            var replacement = entities.SpawnAtPosition("OrganIPCPump", map.GridCoords);
            Assert.That(body.InsertOrgan(root!.Value.Owner, replacement, "pump"), Is.True);

            cooling.Update(1f);
            Assert.That(coolingComp.SpeedMultiplier, Is.EqualTo(1f));
            Assert.That(coolingComp.MissingSeconds, Is.Zero);
            Assert.That(temp.CurrentTemperature, Is.LessThan(hot));
            for (var i = 0; i < 100; i++)
                cooling.Update(1f);

            Assert.That(temp.CurrentTemperature, Is.EqualTo(310.15f).Within(0.1f));
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task OrganicHeartLossStillCausesDelayedDeath()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await pair.CreateTestMap();
        var body = server.System<BodySystem>();

        await server.WaitAssertion(() =>
        {
            var human = entities.SpawnAtPosition("MobHuman", map.GridCoords);
            Assert.That(body.TryGetBodyOrganEntityComps<HeartComponent>(human, out var hearts), Is.True);
            Assert.That(body.RemoveOrgan(hearts!.Single().Owner), Is.True);
            Assert.That(entities.HasComponent<DelayedDeathComponent>(human), Is.True);
            Assert.That(entities.HasComponent<IpcCoolingComponent>(human), Is.False);
        });

        await pair.CleanReturnAsync();
    }
}
