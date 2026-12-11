// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Shared._Reserve.Trigger.Conditions;

/// <summary>
/// Trigger condition: the entity must be inside the given inventory slot.
/// </summary>
[RegisterComponent]
public sealed partial class TriggerConditionInSlotComponent : Component
{
    /// <summary>
    /// Inventory slot name, e.g. "neck", "mask".
    /// </summary>
    [DataField(required: true)]
    public string Slot = default!;
}
