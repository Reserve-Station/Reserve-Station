// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Reserve.Trigger.Conditions;
using Content.Shared.Inventory;
using Content.Shared.Trigger;
using Content.Shared.Trigger.Systems;
using Robust.Shared.Containers;

namespace Content.Server._Reserve.Trigger.Systems;

public sealed partial class TriggerConditionInSlotSystem : EntitySystem
{
    [Dependency] private readonly InventorySystem _inventory = default!;
    [Dependency] private readonly SharedContainerSystem _containers = default!;

    [SubscribeLocalEvent(before: [typeof(DamageOnTriggerSystem)])]
    private void OnTrigger(Entity<TriggerConditionInSlotComponent> ent, ref TriggerEvent args)
    {
        if (!_inventory.TryGetContainingSlot((ent.Owner, null, null), out var slot) || slot.Name != ent.Comp.Slot)
        {
            args.User = null;
            return;
        }

        if (_containers.TryGetContainingContainer(ent.Owner, out var container))
            args.User = container.Owner;
    }
}
