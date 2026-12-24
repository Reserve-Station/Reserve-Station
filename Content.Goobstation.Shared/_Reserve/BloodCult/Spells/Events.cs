// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Actions;
using Content.Shared.DoAfter;
using Content.Shared.FixedPoint;
using Content.Shared.Inventory;
using Content.Goobstation.Shared._Reserve.BloodCult.BloodRites;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Spells;

public sealed partial class BloodCultTeleportEvent : EntityTargetActionEvent;

public sealed partial class BloodCultShacklesEvent : EntityTargetActionEvent
{
    [DataField]
    public EntProtoId ShacklesProto = "ShadowShackles";

    [DataField]
    public TimeSpan MuteDuration = TimeSpan.FromSeconds(5);

    [DataField]
    public TimeSpan KnockdownDuration = TimeSpan.FromSeconds(1);
}

public sealed partial class BloodCultTwistedConstructionEvent : EntityTargetActionEvent;

public sealed partial class BloodCultSummonAuraEvent : InstantActionEvent
{
    [DataField(required: true)]
    public EntProtoId Aura;
}

/// <summary>
/// Places a finished rune under the performer. Only handled if the rune was placed.
/// </summary>
public sealed partial class BloodCultSummonRuneEvent : InstantActionEvent
{
    [DataField(required: true)]
    public ProtoId<BloodRunePrototype> Rune;
}

public sealed partial class SummonEquipmentEvent : InstantActionEvent
{
    [DataField(required: true)]
    public Dictionary<string, EntProtoId> Prototypes = new();
}

public sealed partial class BloodSpearRecalledEvent : InstantActionEvent;

[Serializable, NetSerializable]
public sealed partial class TwistedConstructionDoAfterEvent : SimpleDoAfterEvent;

[Serializable, NetSerializable]
public sealed partial class CreateSpellDoAfterEvent : DoAfterEvent
{
    public EntProtoId ActionProtoId;

    public CreateSpellDoAfterEvent(EntProtoId id)
    {
        ActionProtoId = id;
    }

    public override DoAfterEvent Clone()
        => new CreateSpellDoAfterEvent(ActionProtoId);
}

[Serializable, NetSerializable]
public sealed partial class TeleportActionDoAfterEvent : SimpleDoAfterEvent;

[Serializable, NetSerializable]
public sealed partial class BloodRitesExtractDoAfterEvent : SimpleDoAfterEvent;

/// <summary>
/// Raised on an entity targeted by blood rites attempting to drain blood from it
/// </summary>
[ByRefEvent]
public record struct BloodRitesDrainEvent(Entity<BloodRitesAuraComponent> Rites, EntityUid User, bool Handled = false);

/// <summary>
/// Raised on an item created by using blood rites spell
/// </summary>
[ByRefEvent]
public readonly record struct BloodRitesItemCreatedEvent(FixedPoint2 Cost, FixedPoint2 RemainingBlood);

/// <summary>
/// Relayed to stomach, purges holy water when user is hit using ritual dagger
/// </summary>
[ByRefEvent]
public readonly record struct PurgeStomachHolywaterEvent;
