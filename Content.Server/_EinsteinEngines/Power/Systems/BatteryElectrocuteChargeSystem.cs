// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Electrocution;
using Content.Server.Popups;
using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Shared.Electrocution;
// Reserve edit start: Surgery fixes
using Content.Shared._Reserve.Medical;
using Content.Shared._EinsteinEngines.Silicon.Components;
using Content.Shared.PowerCell;
// Reserve edit end: Surgery fixes
using Content.Shared.Power.Components;
using Robust.Shared.Random;

namespace Content.Server._EinsteinEngines.Power.Systems;

public sealed class BatteryElectrocuteChargeSystem : EntitySystem
{
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly BatterySystem _battery = default!;
    [Dependency] private readonly PowerCellSystem _powerCell = default!; // Reserve edit: Surgery fixes

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BatteryComponent, ElectrocutedEvent>(OnElectrocuted);
        SubscribeLocalEvent<SurgicalBatterySlotComponent, ElectrocutedEvent>(OnSlotElectrocuted); // Reserve edit: Surgery fixes
    }

    // Reserve edit start: Surgery fixes
    private void OnElectrocuted(EntityUid uid, BatteryComponent battery, ElectrocutedEvent args)
        => ChargeBattery(uid, uid, battery, args);

    private void OnSlotElectrocuted(EntityUid uid, SurgicalBatterySlotComponent component, ElectrocutedEvent args)
    {
        if (HasComp<SiliconComponent>(uid) && !HasComp<BatteryComponent>(uid)
            && _powerCell.TryGetBatteryFromSlot(uid, out var cell))
            ChargeBattery(uid, cell.Value.Owner, cell.Value.Comp, args);
    }

    private void ChargeBattery(EntityUid uid, EntityUid batteryUid, BatteryComponent battery, ElectrocutedEvent args)
    {
        if (args.ShockDamage == null || args.ShockDamage <= 0)
            return;

        var charge = Math.Min(args.ShockDamage.Value * args.SiemensCoefficient
            / ElectrocutionSystem.ElectrifiedDamagePerWatt * 2,
                battery.MaxCharge * 0.25f)
            * _random.NextFloat(0.75f, 1.25f);

        var currentCharge = batteryUid == uid ? battery.LastCharge : _battery.GetCharge(batteryUid);
        _battery.SetCharge(batteryUid, currentCharge + charge);

        _popup.PopupEntity(Loc.GetString("battery-electrocute-charge"), uid, uid);
    }
    // Reserve edit end: Surgery fixes
}
