using System.Diagnostics.CodeAnalysis;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._Shitmed.Medical.Surgery.Conditions;
using Content.Shared._Shitmed.Medical.Surgery.Steps;
using Content.Shared.Body.Part;
using Content.Shared._EinsteinEngines.Silicon.Components;
using Content.Shared.Emp;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Item;
using Content.Shared.Power.Components;
using Content.Shared.PowerCell.Components;

namespace Content.Shared._Reserve.Medical;

public sealed class SurgicalBatterySystem : EntitySystem
{
    [Dependency] private readonly ItemSlotsSystem _slots = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<SurgicalBatterySlotComponent, EmpPulseEvent>(OnEmpPulse);
        SubscribeLocalEvent<SurgeryBatteryOperationComponent, SurgeryValidEvent>(OnOperationValid);
        SubscribeLocalEvent<SurgeryBatteryStepComponent, SurgeryStepCompleteCheckEvent>(OnStepComplete);
        SubscribeLocalEvent<SurgeryBatteryStepComponent, SurgeryCanPerformStepEvent>(OnCanPerformStep);
        SubscribeLocalEvent<SurgeryBatteryStepComponent, SurgeryStepEvent>(OnStep);
    }

    private void OnEmpPulse(Entity<SurgicalBatterySlotComponent> ent, ref EmpPulseEvent args)
    {
        // Synths already route the pulse through their power system.
        if (HasComp<SiliconComponent>(ent) && TryGetSlot(ent, out var slot) && slot.Item is { } cell)
            RaiseLocalEvent(cell, ref args);
    }

    private bool TryGetSlot(EntityUid body, [NotNullWhen(true)] out ItemSlot? slot)
    {
        slot = null;
        return HasComp<SurgicalBatterySlotComponent>(body)
               && TryComp<PowerCellSlotComponent>(body, out var powerCell)
               && _slots.TryGetSlot(body, powerCell.CellSlotId, out slot);
    }

    private bool ValidPart(EntityUid body, EntityUid part)
        => TryComp<BodyPartComponent>(part, out var partComp)
           && partComp.Body == body && partComp.PartType == BodyPartType.Chest;

    private void OnOperationValid(Entity<SurgeryBatteryOperationComponent> ent, ref SurgeryValidEvent args)
    {
        if (!ValidPart(args.Body, args.Part)
            || !TryGetSlot(args.Body, out var slot)
            || slot.HasItem == ent.Comp.Insert)
            args.Cancelled = true;
    }

    private void OnStepComplete(Entity<SurgeryBatteryStepComponent> ent, ref SurgeryStepCompleteCheckEvent args)
    {
        if (!ValidPart(args.Body, args.Part)
            || !TryGetSlot(args.Body, out var slot)
            || slot.HasItem != ent.Comp.Insert)
            args.Cancelled = true;
    }

    private bool CompatibleCell(EntityUid uid)
        => HasComp<PowerCellComponent>(uid)
           && HasComp<BatteryComponent>(uid)
           && TryComp<ItemComponent>(uid, out var item)
           && item.Size.Id is "Tiny" or "Small" or "Normal";

    private void OnCanPerformStep(Entity<SurgeryBatteryStepComponent> ent, ref SurgeryCanPerformStepEvent args)
    {
        if (args.IsInvalid || !ent.Comp.Insert || CompatibleCell(args.Tool))
            return;

        args.Invalid = StepInvalidReason.ToolInvalid;
        args.Popup = Loc.GetString("surgery-battery-incompatible");
    }

    private void OnStep(Entity<SurgeryBatteryStepComponent> ent, ref SurgeryStepEvent args)
    {
        if (!ValidPart(args.Body, args.Part)
            || !TryGetSlot(args.Body, out var slot)
            || slot.HasItem == ent.Comp.Insert)
            return;

        if (ent.Comp.Insert && !CompatibleCell(args.Tool))
            return;

        // Only the completed surgical step can access the locked slot.
        _slots.SetLock(args.Body, slot, false);
        try
        {
            if (ent.Comp.Insert)
                _slots.TryInsert(args.Body, slot, args.Tool, args.User);
            else
                _slots.TryEjectToHands(args.Body, slot, args.User, doAfter: false);
        }
        finally
        {
            _slots.SetLock(args.Body, slot, true);
        }
    }
}