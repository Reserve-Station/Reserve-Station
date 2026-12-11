using Content.Goobstation.Common.Physics;
using Robust.Shared.Physics;

namespace Content.Shared._Reserve.Physics;

[ByRefEvent]
public readonly record struct ComplexJointUpdateEvent(EntityUid Uid, Dictionary<string, HashSet<EntityUid>> UpdatedIds);

[ByRefEvent]
public record struct ComplexJointCollisionEvent(
    EntityUid Origin,
    RayCastResults Hit,
    EntityUid Target,
    ComplexJointVisualsData Data,
    bool BlockNextCollisions = false);

[ByRefEvent]
public record struct BeforeContinuousBeamDamagedEvent(EntityUid Uid, EntityUid Target, bool Cancelled = false);

[ByRefEvent]
public readonly record struct AfterContinuousBeamDamagedEvent(EntityUid Uid, EntityUid Target);

[ByRefEvent]
public readonly record struct ContinuousBeamStoppedFiringEvent;

[ByRefEvent]
public record struct BeforeContinuousBeamDamageTickEvent(
    Entity<ReserveContinuousBeamGunComponent, ComplexJointVisualsComponent> Ent,
    bool Cancelled = false);
