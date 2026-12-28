// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server._EinsteinEngines.Silicon.Charge;
using Content.Server.Power.EntitySystems;
using Content.Server.Temperature.Systems;
using Content.Shared._Reserve.Mobs;
using Content.Shared._Shitmed.Medical.Surgery.Traumas;
using Content.Shared.Body.Systems;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Systems;
using Content.Shared.Temperature.Components;

namespace Content.Server._Reserve.Mobs;

public sealed class IpcCoolingSystem : EntitySystem
{
    [Dependency] private readonly SiliconChargeSystem _silicon = default!;
    [Dependency] private readonly BatterySystem _battery = default!;
    [Dependency] private readonly SharedBodySystem _body = default!;
    [Dependency] private readonly MobStateSystem _mob = default!;
    [Dependency] private readonly MovementSpeedModifierSystem _movement = default!;
    [Dependency] private readonly TemperatureSystem _temperature = default!;

    private float _elapsed;

    public override void Update(float frameTime)
    {
        _elapsed += frameTime;
        if (_elapsed < 1f)
            return;

        var elapsed = _elapsed;
        _elapsed = 0f;
        var query = EntityQueryEnumerator<IpcCoolingComponent, TemperatureComponent>();
        while (query.MoveNext(out var uid, out var cooling, out var temperature))
        {
            var hasPump = _body.TryGetBodyOrganEntityComps<IpcCoolantPumpComponent>(uid, out var pumps)
                && pumps.Any(pump => pump.Comp2.Enabled && pump.Comp2.OrganSeverity != OrganSeverity.Destroyed
                    && !TerminatingOrDeleted(pump.Owner));

            var powered = _mob.IsAlive(uid) && _silicon.TryGetSiliconBattery(uid, out _, out var battery)
                && _battery.GetCharge(battery.Value) > 0f;

            if (hasPump)
            {
                if (cooling.MissingSeconds > 0f)
                    cooling.Recovering = true;

                cooling.MissingSeconds = 0f;
                SetSpeedMultiplier(uid, cooling, 1f);

                if (cooling.Recovering && powered)
                {
                    var excess = temperature.CurrentTemperature - cooling.OperatingTemperature;
                    if (excess <= 0f)
                        cooling.Recovering = false;
                    else
                    {
                        var coolingDegrees = Math.Min(excess, cooling.RecoveryCoolingRate * elapsed);
                        ChangeTemperature(uid, temperature, -coolingDegrees);
                    }
                }

                continue;
            }

            // A powered-down chassis no longer generates heat.
            if (!powered)
                continue;

            cooling.Recovering = false;
            cooling.MissingSeconds += elapsed;
            var progress = Math.Clamp(cooling.MissingSeconds / cooling.SlowdownTime, 0f, 1f);
            var slowdown = cooling.InitialSlowdown + (cooling.MaximumSlowdown - cooling.InitialSlowdown) * progress;
            SetSpeedMultiplier(uid, cooling, 1f - slowdown);

            // Without coolant circulation, heat output rises gradually. Ambient heat transfer still applies.
            var heatingRate = Math.Min(cooling.MaximumHeatingRate,
                cooling.InitialHeatingRate + cooling.HeatingRateIncrease * cooling.MissingSeconds);
            ChangeTemperature(uid, temperature, heatingRate * elapsed);
        }
    }

    private void SetSpeedMultiplier(EntityUid uid, IpcCoolingComponent cooling, float multiplier)
    {
        if (Math.Abs(cooling.SpeedMultiplier - multiplier) < 0.0001f)
            return;

        cooling.SpeedMultiplier = multiplier;
        Dirty(uid, cooling);
        _movement.RefreshMovementSpeedModifiers(uid);
    }

    private void ChangeTemperature(EntityUid uid, TemperatureComponent temperature, float degrees)
    {
        var heatCapacity = _temperature.GetHeatCapacity(uid, temperature);
        _temperature.ChangeHeat(uid, degrees * heatCapacity, ignoreHeatResistance: true, temperature: temperature);
    }
}
