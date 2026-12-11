// SPDX-FileCopyrightText: 2026 Space Station 14 Contributors

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using System.Linq;
using Content.Goobstation.Common.BlockTeleport;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Gravity;
using Content.Shared.Interaction;
using Content.Shared.Movement.Systems;
using Content.Shared.Heretic;
using Content.Shared.Heretic.Components;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Void;
using Content.Shared.Heretic.Prototypes;

/* Reserve: removed
//
// SPDX-License-Identifier: AGPL-3.0-or-later


*/
namespace Content.Shared._Shitcode.Heretic.Systems.Abilities;

public abstract partial class SharedHereticAbilitySystem
{
    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnRefreshFriction(Entity<AristocratComponent> ent, ref RefreshWeightlessModifiersEvent args)
    // Reserve end
    {
        // Reserve start: Trauma heretic
        // Intentionally don't multiply the values to prevent void ascended moths to be extra speedy
        args.WeightlessFriction = ent.Comp.Friction;
        args.WeightlessAcceleration = ent.Comp.Acceleration;
        args.WeightlessModifier = ent.Comp.Modifier;
        // Reserve end
    }

    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnIsWeightless(Entity<AristocratComponent> ent, ref IsWeightlessEvent args)
    {
        args.Handled = true;
        args.IsWeightless = true;
    }

    [SubscribeLocalEvent]
    // Reserve end
    private void OnVoidConduit(HereticVoidConduitEvent args)
    {
        if (!TryUseAbility(args))
            return;

        PredictedSpawnAtPosition(args.VoidConduit, Transform(args.Performer).Coordinates);
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnVoidBlink(HereticVoidBlinkEvent args)
    {
        if (!TryUseAbility(args, false))
            return;

        Heretic.TryGetHereticComponent(args.Performer, out var heretic, out _);

        var ent = args.Performer;

        var path = heretic?.CurrentPath ?? HereticPath.Void; // Reserve: Trauma heretic

        var ev = new TeleportAttemptEvent();
        RaiseLocalEvent(ent, ref ev);
        if (ev.Cancelled)
            return;

        var target = _transform.ToMapCoordinates(args.Target);
        if (!Examine.InRangeUnOccluded(ent, target)) // Reserve: Trauma heretic
        {
            Popup.PopupEntity(Loc.GetString("heretic-ability-fail-cant-see"), ent, ent); // Reserve: Trauma heretic
            return;
        }

        var people = GetNearbyPeople(ent, args.Radius, path);
        var xform = Transform(ent);

        PredictedSpawnAtPosition(args.InEffect, xform.Coordinates);
        _transform.SetCoordinates(ent, xform, args.Target);
        PredictedSpawnAtPosition(args.OutEffect, args.Target);

        var condition = path == HereticPath.Void; // Reserve: Trauma heretic

        people.AddRange(GetNearbyPeople(ent, args.Radius, path));
        foreach (var pookie in people.ToHashSet())
        {
            if (condition)
                Voidcurse.DoCurse(pookie, 2);
            _dmg.ChangeDamage(pookie.Owner, args.Damage, origin: ent, targetPart: TargetBodyPart.Vital); // Reserve: Trauma heretic
        }

        args.Handled = true;
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnVoidPull(HereticVoidPullEvent args)
    {
        if (!TryUseAbility(args))
            return;

        Heretic.TryGetHereticComponent(args.Performer, out var heretic, out _);

        var ent = args.Performer;

        // Reserve start: Trauma heretic
        var path = heretic?.CurrentPath ?? HereticPath.Void;
        var condition = path == HereticPath.Void;
        // Reserve end
        var coords = Transform(ent).Coordinates;

        var pookies = GetNearbyPeople(ent, args.Radius, path);
        foreach (var pookie in pookies)
        {
            _dmg.ChangeDamage(pookie.Owner, args.Damage, origin: ent, targetPart: TargetBodyPart.Vital); // Reserve: Trauma heretic

            _stun.TryKnockdown(pookie.Owner, args.KnockDownTime, refresh: true, drop: args.DropItems); // Reserve: Trauma heretic

            if (condition)
                Voidcurse.DoCurse(pookie, 3);

            _throw.TryThrow(pookie, coords);
        }

        PredictedSpawnAtPosition(args.InEffect, coords);
    }
}
