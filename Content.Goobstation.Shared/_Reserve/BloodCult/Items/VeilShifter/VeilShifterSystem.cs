// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Charges.Components;
using Content.Shared.Charges.Systems;
using Content.Shared.Coordinates.Helpers;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction.Events;
using Content.Shared.Maps;
using Content.Shared.Physics;
using Content.Shared.Popups;
using Content.Shared.Random.Helpers;
using Content.Goobstation.Shared.Teleportation.Systems;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Items.VeilShifter;

public sealed partial class VeilShifterSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedChargesSystem _charges = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private TeleportSystem _teleport = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private TurfSystem _turf = default!;
    [Dependency] private EntityQuery<MapGridComponent> _gridQuery = default!;

    [SubscribeLocalEvent(after: [typeof(SharedChargesSystem)])]
    private void OnMapInit(Entity<VeilShifterComponent> ent, ref MapInitEvent args)
    {
        _appearance.SetData(ent, VeilShifterVisuals.HasCharges, _charges.HasCharges(ent.Owner, 1));
    }

    [SubscribeLocalEvent]
    private void OnUseInHand(EntityUid uid, VeilShifterComponent comp, UseInHandEvent args)
    {
        Entity<VeilShifterComponent> veil = (uid, comp);
        var user = args.User;
        if (args.Handled || !_hands.IsHolding(user, veil, out _))
            return;
        if (!_cult.IsCultist(user))
        {
            args.Handled = true;
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-veil-failed", ("name", Name(veil))), veil, user);
            _hands.TryDrop(user, veil.Owner);
            return;
        }

        if (!TryComp<LimitedChargesComponent>(veil, out var charges) ||
            !_charges.HasCharges((veil.Owner, charges), 1))
            return;

        if (!Teleport(veil, user))
            return;

        _charges.TryUseCharge((veil.Owner));
        _appearance.SetData(veil, VeilShifterVisuals.HasCharges, _charges.HasCharges(veil.Owner, 1));
        args.Handled = true;
    }

    private bool Teleport(Entity<VeilShifterComponent> veil, EntityUid user)
    {
        var xform = Transform(user);

        EntityCoordinates coords = default;
        var direction = xform.LocalRotation.GetDir().ToVec();
        var offset = xform.LocalRotation.ToWorldVec().Normalized();

        var foundPos = false;

        var rand = SharedRandomExtensions.PredictedRandom(_timing, GetNetEntity(veil));
        // tries20 my beloved
        for (var i = 0; i < veil.Comp.Attempts; i++)
        {
            var distance = rand.Next(veil.Comp.TeleportDistanceMin, veil.Comp.TeleportDistanceMax);
            coords = xform.Coordinates.Offset(offset + direction * distance).SnapToGrid();

            if (_transform.GetGrid(coords) is {} gridUid &&
                _gridQuery.TryComp(gridUid, out var grid) &&
                _map.TryGetTileRef(gridUid, grid, coords, out var tile) &&
                !tile.Tile.IsEmpty && !_turf.IsTileBlocked(tile, CollisionGroup.MobMask))
            {
                foundPos = true;
                break;
            }
        }

        if (!foundPos)
        {
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("veil-shifter-cant-teleport"), veil, user);
            return false;
        }

        var oldCoords = xform.Coordinates;
        if (!_teleport.Teleport(user, coords, user: user, pulled: true))
        {
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("veil-shifter-teleport-blocked"), veil, user);
            return false;
        }

        _audio.PlayPredicted(veil.Comp.TeleportOutSound, oldCoords, user);
        _audio.PlayPredicted(veil.Comp.TeleportInSound, coords, user);
        PredictedSpawnAtPosition(veil.Comp.TeleportInEffect, coords);
        PredictedSpawnAtPosition(veil.Comp.TeleportOutEffect, oldCoords);
        return true;
    }
}
