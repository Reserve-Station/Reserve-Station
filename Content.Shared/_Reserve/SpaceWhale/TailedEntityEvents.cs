using Content.Shared.Actions;

namespace Content.Shared._Reserve.SpaceWhale;

[ByRefEvent]
public record struct GetTailedEntitySegmentCountEvent(int Amount);

[ByRefEvent]
public readonly record struct UpdateTailedEntitySegmentCountEvent(int Amount);

public sealed partial class TailedEntityForceContractEvent : InstantActionEvent;
