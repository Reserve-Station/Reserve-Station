using Content.Shared._Reserve.Heretic.Events;
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Damage;
using Content.Shared.Inventory;
using Robust.Shared.Utility;

namespace Content.Shared._Reserve.Heretic.Events;

[ByRefEvent]
public record struct BeforeDamageOtherOnHitEvent(
    EntityUid? User,
    EntityUid Target,
    DamageSpecifier BaseDamage,
    DamageSpecifier BonusDamage,
    bool Cancelled = false);

[ByRefEvent]
public record struct TookStaminaDamageEvent(EntityUid Target, EntityUid? Source, float Amount);

[ByRefEvent]
public record struct BeforeMovespeedModifierAppliedEvent(float WalkModifier, float SprintModifier) : IInventoryRelayEvent
{
    public SlotFlags TargetSlots => SlotFlags.WITHOUT_POCKET;
}

[ByRefEvent]
public record struct GetFirestackPassiveModifierEvent(bool OnFire, bool Resisting, float Modifier) : IInventoryRelayEvent
{
    public SlotFlags TargetSlots => SlotFlags.OUTERCLOTHING;
}

[ByRefEvent]
public record struct ShouldExtinguishInSpaceEvent(bool Cancelled = false) : IInventoryRelayEvent
{
    public SlotFlags TargetSlots => SlotFlags.OUTERCLOTHING;
}

[ByRefEvent]
public record struct NoFirestacksUpdateEvent(EntityUid Uid, bool Handled = false) : IInventoryRelayEvent
{
    public SlotFlags TargetSlots => SlotFlags.OUTERCLOTHING;
}

[ByRefEvent]
public record struct CanSeeOnCameraEvent(EntityUid Uid, bool Cancelled = false) : IInventoryRelayEvent
{
    public SlotFlags TargetSlots => SlotFlags.OUTERCLOTHING;
}

[ByRefEvent]
public readonly record struct ConsumingFoodEvent(EntityUid Food, FixedPoint2 Volume);

[ByRefEvent]
public record struct ShouldDoorCrushEvent(bool ShouldCrush, TimeSpan CrushDelay);

[ByRefEvent]
public record struct UserExaminedEvent(FormattedMessage Message, EntityUid Examined);

[ByRefEvent]
public record struct GetExamineNameEvent(Entity<MetaDataComponent> Ent, string? Result = null);
