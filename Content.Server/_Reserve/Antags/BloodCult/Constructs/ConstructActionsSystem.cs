// Based on wwdpublic (White Dream) Blood Cult
using System.Numerics;
using Content.Server.DoAfter;
using Content.Shared._Reserve.Antags.BloodCult.Construct;
using Content.Shared._Reserve.Antags.BloodCult.PhaseShift;
using Content.Shared._Reserve.Antags.BloodCult.Spells;
using Content.Shared.Construction.EntitySystems;
using Content.Shared.DoAfter;
using Content.Shared.StatusEffect;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Server.Audio;
using Robust.Server.Containers;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.Antags.BloodCult.Constructs;

public sealed class ConstructActionsSystem : EntitySystem
{
    [Dependency] private readonly ITileDefinitionManager _tileDef = default!;

    [Dependency] private readonly AnchorableSystem _anchorable = default!;
    [Dependency] private readonly AudioSystem _audio = default!;
    [Dependency] private readonly ContainerSystem _container = default!;
    [Dependency] private readonly DoAfterSystem _doAfter = default!;
    [Dependency] private readonly MapSystem _mapSystem = default!;
    [Dependency] private readonly SharedGunSystem _gunSystem = default!;
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;
#pragma warning disable CS0618
    [Dependency] private readonly StatusEffectsSystem _statusEffects = default!;
#pragma warning restore CS0618
    [Dependency] private readonly TransformSystem _transform = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<PhaseShiftEvent>(OnPhaseShift);
        SubscribeLocalEvent<BloodCultPlaceTileEntityEvent>(OnPlaceTileEntityEvent);
        SubscribeLocalEvent<BloodCultPlaceTileEntityDoAfterEvent>(OnPlaceTileEntityDoAfter);
        SubscribeLocalEvent<BloodCultProjectileSpellEvent>(OnProjectileSpell);
    }

    private void OnProjectileSpell(BloodCultProjectileSpellEvent ev)
    {
        if (ev.Handled)
            return;

        ev.Handled = true;

        var xform = Transform(ev.Performer);
        var fromMap = _transform.ToMapCoordinates(xform.Coordinates);
        var userVelocity = _physics.GetMapLinearVelocity(ev.Performer);

        var ent = Spawn(ev.Prototype, fromMap);
        var direction = _transform.ToMapCoordinates(ev.Target).Position - fromMap.Position;
        if (direction == Vector2.Zero)
            direction = xform.LocalRotation.ToVec();

        _gunSystem.ShootProjectile(ent, direction, userVelocity, ev.Performer, ev.Performer, ev.ProjectileSpeed);

        if (ev.Entity != null)
            _gunSystem.SetTarget(ent, ev.Entity.Value, out _);
    }

    private void OnPhaseShift(PhaseShiftEvent ev)
    {
        if (ev.Handled)
            return;

#pragma warning disable CS0618
        if (_statusEffects.TryAddStatusEffect<BloodCultPhaseShiftedComponent>(
                ev.Performer,
                ev.StatusEffectId,
                ev.Duration,
                true))
#pragma warning restore CS0618
        {
            ev.Handled = true;
        }
    }

    private void OnPlaceTileEntityEvent(BloodCultPlaceTileEntityEvent args)
    {
        if (args.Handled)
            return;

        if (args.Length != 0)
        {
            if (CheckTileBlocked(args.Target, args.BlockedCollisionLayer, args.BlockedCollisionMask))
                return;

            var ev = new BloodCultPlaceTileEntityDoAfterEvent
            {
                Coordinates = GetNetCoordinates(args.Target),
                Entities = args.Entities,
                TileId = args.TileId,
                Audio = args.Audio,
                BlockedCollisionLayer = args.BlockedCollisionLayer,
                BlockedCollisionMask = args.BlockedCollisionMask
            };

            var doAfter = new DoAfterArgs(EntityManager, args.Performer, args.Length, ev, null)
            {
                BlockDuplicate = true,
                BreakOnDamage = true,
                CancelDuplicate = true,
                BreakOnMove = true,
                Broadcast = true
            };

            if (_doAfter.TryStartDoAfter(doAfter))
                args.Handled = true;
            return;
        }

        if (!CreationTileEntity(
                args.Performer,
                args.Target,
                args.TileId,
                args.Entities,
                args.Audio,
                args.BlockedCollisionLayer,
                args.BlockedCollisionMask))
            return;

        args.Handled = true;
    }

    private void OnPlaceTileEntityDoAfter(BloodCultPlaceTileEntityDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled)
            return;

        if (!CreationTileEntity(
                args.User,
                GetCoordinates(args.Coordinates),
                args.TileId,
                args.Entities,
                args.Audio,
                args.BlockedCollisionLayer,
                args.BlockedCollisionMask))
            return;

        args.Handled = true;
    }

    private bool CreationTileEntity(
        EntityUid user,
        EntityCoordinates coordinates,
        string? tileId,
        List<EntProtoId>? entProtoIds,
        SoundSpecifier? audio,
        int collisionLayer = 0,
        int collisionMask = 0)
    {
        if (_container.IsEntityOrParentInContainer(user))
            return false;

        if (tileId != null)
        {
            if (_transform.GetGrid(coordinates) is not { } grid || !TryComp(grid, out MapGridComponent? mapGrid))
                return false;

            var tileDef = _tileDef[tileId];
            var tile = new Tile(tileDef.TileId);

            _mapSystem.SetTile(grid, mapGrid, coordinates, tile);
        }

        _audio.PlayPvs(audio, coordinates);

        if (entProtoIds == null || CheckTileBlocked(coordinates, collisionLayer, collisionMask))
            return false;

        foreach (var entProtoId in entProtoIds)
            Spawn(entProtoId, coordinates);

        return true;
    }

    private bool CheckTileBlocked(EntityCoordinates coordinates, int collisionLayer = 0, int collisionMask = 0)
    {
        if (_transform.GetGrid(coordinates) is not { } grid || !TryComp(grid, out MapGridComponent? mapGrid))
            return true;

        var tileIndices = _mapSystem.TileIndicesFor(grid, mapGrid, coordinates);
        return !_anchorable.TileFree(mapGrid, tileIndices, collisionLayer, collisionMask);
    }
}
