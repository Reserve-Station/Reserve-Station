// SPDX-FileCopyrightText: 2025 Goob Station Contributors
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Map;
using Robust.Shared.Serialization;

namespace Content.Goobstation.Common.Heretic;

[Serializable, NetSerializable]
public sealed class ButtonTagPressedEvent(string id, NetEntity user, NetCoordinates coords) : EntityEventArgs
{
    public NetEntity User = user;

    public NetCoordinates Coords = coords;

    public string Id = id;
}

[ByRefEvent]
public record struct HereticCheckEvent(EntityUid Uid, bool Result = false);

[ByRefEvent]
public record struct GetVirtualItemBlockingEntityEvent(EntityUid Uid);

// Reserve start: Trauma heretic common events
[ByRefEvent]
public record struct BeforeAccessReaderCheckEvent(bool Cancelled = false);

[ByRefEvent]
public record struct BeforeHolosignUsedEvent(EntityUid User, EntityCoordinates ClickLocation, bool Handled = false, bool Cancelled = false);

[ByRefEvent]
public record struct BeforeSpawnPullingVirtualItemsEvent(EntityUid Puller, EntityUid Pulled, bool Cancelled = false);

[ByRefEvent]
public record struct GetGrabMovespeedEvent(float Speed);

[ByRefEvent]
public record struct CanStandWhileImmobileEvent(bool CanStand = false);

[ByRefEvent]
public record struct GetExamineRangeEvent(float Range);

[ByRefEvent]
public record struct ShouldBlockContextMenuEvent(EntityUid Target, bool ShouldBlock = false);

[ByRefEvent]
public readonly record struct FireStacksChangedEvent(EntityUid Uid, float FireStacks);

[ByRefEvent]
public record struct ParentPacketReceiveAttemptEvent(bool Cancelled = false);

[ByRefEvent]
public record struct ValidateInstantWorldTargetActionEvent(EntityUid User, EntityUid Provider, bool Result = false);

[ByRefEvent]
public readonly record struct TryPerformInstantWorldTargetActionEvent;
// Reserve end
