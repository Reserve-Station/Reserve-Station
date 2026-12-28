// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server._EinsteinEngines.Silicon.Charge;
using Content.Server.Power.EntitySystems;
using Content.Shared._Reserve.Mobs;
using Content.Shared._Shitmed.Body.Organ;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Actions;
using Content.Shared.Actions.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Movement.Components;
using Content.Shared.StatusEffectNew;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.FixedPoint;
using Content.Shared.Jittering;
using Content.Shared.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Stunnable;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class IpcSelfRestartTest
{
    private static readonly ProtoId<DamageTypePrototype> Blunt = "Blunt";

    [TestCase(1f, 0, false, "none", true)]
    [TestCase(0.25f, 0, false, "none", false)]
    [TestCase(0f, 0, false, "none", false)]
    [TestCase(1f, 110, false, "none", false)]
    [TestCase(1f, 0, true, "none", false)]
    [TestCase(1f, 0, false, "charge", false)]
    [TestCase(1f, 0, false, "damage", false)]
    [TestCase(1f, 0, false, "cancel", false)]
    [TestCase(1f, 0, false, "manual", false)]
    [TestCase(1f, 0, false, "body", false)]
    public async Task RestartRequiresHealthyBodyAndCharge(float chargeFraction, int damageAmount, bool debrained, string interrupt, bool success)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await pair.CreateTestMap();
        var states = server.System<MobStateSystem>();
        var actions = server.System<SharedActionsSystem>();
        var battery = server.System<BatterySystem>();
        var silicon = server.System<SiliconChargeSystem>();
        var damage = server.System<DamageableSystem>();
        var doAfter = server.System<SharedDoAfterSystem>();
        var protos = server.ResolveDependency<IPrototypeManager>();
        var minds = server.System<SharedMindSystem>();
        var timing = server.ResolveDependency<IGameTiming>();
        var ipc = EntityUid.Invalid;
        var batteryEntity = EntityUid.Invalid;
        var maxCharge = 0f;
        var before = 0f;
        var action = EntityUid.Invalid;
        var startingMind = EntityUid.Invalid;
        var initialStaminaDamage = 0f;
        var status = server.System<StatusEffectsSystem>();
        var outsider = EntityUid.Invalid;
        var shouldStart = chargeFraction > 0.25f && damageAmount < 100 && !debrained;

        await server.WaitAssertion(() =>
        {
            ipc = entities.SpawnAtPosition("MobIPC", map.GridCoords);
            var component = entities.GetComponent<IpcSelfRestartComponent>(ipc);
            Assert.That(component.ActionEntity, Is.Null, "restart is available while alive");

            if (damageAmount > 0)
                damage.TryChangeDamage(ipc, new DamageSpecifier(protos.Index(Blunt), FixedPoint2.New(damageAmount)),
                    ignoreResistances: true, targetPart: TargetBodyPart.Chest, canMiss: false);

            if (debrained)
                entities.EnsureComponent<DebrainedComponent>(ipc);

            states.ChangeMobState(ipc, MobState.Dead);
            Assert.That(component.ActionEntity, Is.Not.Null);
            action = component.ActionEntity!.Value;
            Assert.That(silicon.TryGetSiliconBattery(ipc, out var cell, out var batteryUid), Is.True);
            maxCharge = cell!.MaxCharge;
            batteryEntity = batteryUid!.Value;
            battery.SetCharge(batteryEntity, maxCharge * chargeFraction);
            before = battery.GetCharge(batteryEntity);

            outsider = entities.SpawnAtPosition("MobHuman", map.GridCoords);
            if (interrupt == "body")
            {
                startingMind = minds.CreateMind(null, "IPC restart tester");
                minds.TransferTo(startingMind, ipc);
            }
            Assert.That(actions.TryPerformAction(outsider, new RequestPerformActionEvent(entities.GetNetEntity(action))), Is.False);
            Assert.That(actions.TryPerformAction(ipc, new RequestPerformActionEvent(entities.GetNetEntity(action))), Is.True);
            Assert.That(component.PendingRestart.HasValue, Is.EqualTo(shouldStart));
            Assert.That(states.IsDead(ipc), Is.True);
            Assert.That(battery.GetCharge(batteryEntity), Is.EqualTo(before).Within(0.01f));

            if (shouldStart)
                Assert.That(actions.TryPerformAction(ipc, new RequestPerformActionEvent(entities.GetNetEntity(action))), Is.False);
        });

        if (shouldStart)
        {
            await server.WaitRunTicks(timing.TickRate * 4);
            await server.WaitAssertion(() =>
            {
                var component = entities.GetComponent<IpcSelfRestartComponent>(ipc);
                Assert.That(states.IsDead(ipc), Is.True);
                Assert.That(component.PendingRestart, Is.Not.Null);
                Assert.That(battery.GetCharge(batteryEntity), Is.EqualTo(before).Within(0.01f));

                switch (interrupt)
                {
                    case "charge":
                        battery.SetCharge(batteryEntity, maxCharge * 0.1f);
                        before = battery.GetCharge(batteryEntity);
                        break;
                    case "damage":
                        damage.TryChangeDamage(ipc, new DamageSpecifier(protos.Index(Blunt), FixedPoint2.New(110)),
                            ignoreResistances: true, targetPart: TargetBodyPart.Chest, canMiss: false);
                        break;
                    case "cancel":
                        doAfter.Cancel(component.PendingRestart);
                        break;
                    case "body":
                        minds.TransferTo(startingMind, outsider);
                        break;
                    case "manual":
                        states.ChangeMobState(ipc, MobState.Alive);
                        break;
                }
            });
            await server.WaitRunTicks(timing.TickRate * 4 + 2);
        }

        await server.WaitAssertion(() =>
        {
            var component = entities.GetComponent<IpcSelfRestartComponent>(ipc);
            Assert.That(component.PendingRestart, Is.Null);
            Assert.That(states.IsAlive(ipc), Is.EqualTo(success || interrupt == "manual"));
            Assert.That(battery.GetCharge(batteryEntity), Is.EqualTo(before - (success ? maxCharge * 0.2f : 0f)).Within(0.01f));

            if (success)
            {
                Assert.That(component.ActionEntity, Is.Null);
                Assert.That(entities.HasComponent<StunnedComponent>(ipc), Is.True);
                Assert.That(entities.HasComponent<KnockedDownComponent>(ipc), Is.True);
                Assert.That(entities.HasComponent<JitteringComponent>(ipc), Is.True);
                Assert.That(component.SpeechFaultUntil, Is.GreaterThan(timing.CurTime + TimeSpan.FromSeconds(5)));
                Assert.That(component.RestartCooldown, Is.EqualTo(TimeSpan.FromSeconds(480)));
                Assert.That((component.CooldownUntil - timing.CurTime).TotalSeconds, Is.InRange(479d, 480d));
            }
            else
            {
                Assert.That(component.SpeechFaultUntil, Is.EqualTo(TimeSpan.Zero));
                Assert.That(component.CooldownUntil, Is.EqualTo(TimeSpan.Zero));
                if (interrupt != "manual")
                    Assert.That(component.ActionEntity, Is.EqualTo(action));
            }
        });

        if (success)
        {
            await server.WaitRunTicks(timing.TickRate * 3 + 2);
            await server.WaitAssertion(() =>
            {
                var component = entities.GetComponent<IpcSelfRestartComponent>(ipc);
                Assert.That(entities.HasComponent<StunnedComponent>(ipc), Is.False);
                Assert.That(entities.HasComponent<JitteringComponent>(ipc), Is.True);
                Assert.That(component.SpeechFaultUntil, Is.GreaterThan(timing.CurTime));
                Assert.That(status.TryGetStatusEffect(ipc, "IpcRestartRecoverySlowdown", out var effect), Is.True);
                var slowdown = entities.GetComponent<MovementModStatusEffectComponent>(effect!.Value);
                Assert.That(slowdown.WalkSpeedModifier, Is.EqualTo(0.85f));
                Assert.That(slowdown.SprintSpeedModifier, Is.EqualTo(0.85f));
                initialStaminaDamage = entities.GetComponent<StaminaComponent>(ipc).StaminaDamage;
            });
            await server.WaitRunTicks(timing.TickRate * 2);
            await server.WaitAssertion(() =>
            {
                var stamina = entities.GetComponent<StaminaComponent>(ipc);
                Assert.That(stamina.StaminaDamage - initialStaminaDamage, Is.EqualTo(stamina.CritThreshold * 0.10f).Within(0.1f));
                Assert.That(entities.HasComponent<JitteringComponent>(ipc), Is.True);
            });
            await server.WaitRunTicks(timing.TickRate * 3 + 2);
            await server.WaitAssertion(() =>
            {
                var component = entities.GetComponent<IpcSelfRestartComponent>(ipc);
                Assert.That(component.SpeechFaultUntil, Is.LessThanOrEqualTo(timing.CurTime));
                Assert.That(component.NextRecoveryDrain, Is.Null);
                Assert.That(status.HasStatusEffect(ipc, "IpcRestartRecoverySlowdown"), Is.False);
                Assert.That(entities.HasComponent<JitteringComponent>(ipc), Is.False);
                var stamina = entities.GetComponent<StaminaComponent>(ipc);
                Assert.That(stamina.StaminaDamage - initialStaminaDamage, Is.EqualTo(stamina.CritThreshold * 0.25f).Within(0.1f));
                states.ChangeMobState(ipc, MobState.Dead);
                Assert.That(component.ActionEntity, Is.Not.Null);
                var cooldownAction = component.ActionEntity!.Value;
                var cooldown = entities.GetComponent<ActionComponent>(cooldownAction).Cooldown;
                Assert.That(cooldown, Is.Not.Null);
                Assert.That(cooldown!.Value.End, Is.EqualTo(component.CooldownUntil));
                Assert.That(cooldown.Value.End - cooldown.Value.Start, Is.EqualTo(TimeSpan.FromSeconds(480)));
                Assert.That(actions.TryPerformAction(ipc, new RequestPerformActionEvent(entities.GetNetEntity(cooldownAction))), Is.False);
            });
        }

        await pair.CleanReturnAsync();
    }
}
