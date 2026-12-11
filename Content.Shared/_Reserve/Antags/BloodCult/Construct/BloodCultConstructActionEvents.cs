// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared.Actions;
using Content.Shared.DoAfter;
using Robust.Shared.Audio;
using Robust.Shared.Map;
using Robust.Shared.Physics.Dynamics;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Reserve.Antags.BloodCult.Construct;

/// <summary>
/// Event for placing a tile and/or spawning multiple entities at a specified position on the map with an optional delay.
/// </summary>
public sealed partial class BloodCultPlaceTileEntityEvent : WorldTargetActionEvent
{
    /// <summary>
    /// Prototypes of the entities to be spawned.
    /// </summary>
    [DataField]
    public List<EntProtoId>? Entities;

    /// <summary>
    /// Identifier of the tile to be placed.
    /// </summary>
    [DataField]
    public string? TileId;

    /// <summary>
    /// Sound played when the action is performed.
    /// </summary>
    [DataField]
    public SoundSpecifier? Audio;

    [DataField(customTypeSerializer: typeof(FlagSerializer<CollisionMask>))]
    public int BlockedCollisionMask;

    [DataField(customTypeSerializer: typeof(FlagSerializer<CollisionLayer>))]
    public int BlockedCollisionLayer;

    /// <summary>
    /// Duration of the action in seconds.
    /// </summary>
    [DataField]
    public float Length;
}

/// <summary>
/// DoAfter event for completing a delayed <see cref="BloodCultPlaceTileEntityEvent"/>.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class BloodCultPlaceTileEntityDoAfterEvent : DoAfterEvent
{
    public NetCoordinates Coordinates;

    public List<EntProtoId>? Entities;

    public string? TileId;

    public SoundSpecifier? Audio;

    public int BlockedCollisionMask;

    public int BlockedCollisionLayer;

    public override DoAfterEvent Clone() => this;
}

/// <summary>
/// Fires a construct spell projectile at the target with a configurable speed.
/// </summary>
public sealed partial class BloodCultProjectileSpellEvent : WorldTargetActionEvent
{
    [DataField(required: true)]
    public EntProtoId Prototype;

    [DataField]
    public float ProjectileSpeed = 6f;
}
