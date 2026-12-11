// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Polymorph.Components;
using Content.Server.GameTicking.Rules;
using Content.Server._Reserve.Heretic.Components;
using Content.Server._Reserve.Heretic.Components.PathSpecific;
using Content.Server._Reserve.Heretic.Systems;
using Content.Server._Reserve.Heretic.Systems.PathSpecific;
using Content.Server.Heretic.Components;
using Content.Server.Heretic.Components.PathSpecific;
using Content.Server.Heretic.EntitySystems;
using Content.Server.Heretic.EntitySystems.PathSpecific;
using Content.Shared.Heretic;
using Content.Shared.Actions;
using Content.Shared.Atmos;
using Content.Shared.Ghost;
using Content.Shared.Polymorph;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.Side;
using Content.Shared._Reserve.Heretic.Events;

using Robust.Shared.Prototypes;
using Content.Shared.Heretic.Prototypes;

namespace Content.Server.Heretic.Abilities;

public sealed partial class HereticAbilitySystem
{
/* Reserve: removed
    protected override void SubscribeSide()
*/
    // Reserve start: Trauma heretic
    private readonly HashSet<Entity<ReflectiveSurfaceComponent>> _mirrors = new();

    [SubscribeLocalEvent]
    private void OnAddMindComponents(Entity<HereticComponent> ent, ref HereticAddMindComponentsEvent args)
    {
/* Reserve: removed
        base.SubscribeSide();

        SubscribeLocalEvent<EventHereticCleave>(OnCleave);
*/
        EntityManager.AddComponents(ent, args.AddedComponents);
    }

/* Reserve: removed
    private void OnCleave(EventHereticCleave args)
*/
    [SubscribeLocalEvent]
    private void OnRemoveAction(Entity<HereticComponent> ent, ref HereticRemoveActionEvent args)
    {
/* Reserve: removed
        if (!TryUseAbility(args))
*/
        if (!_actions.TryGetActionById(ent.Owner, args.Action, out var act))
            return;

/* Reserve: removed
        args.Handled = true;
*/
        _actionContainer.RemoveAction(act.Value.AsNullable());
    }

/* Reserve: removed
        if (!args.Target.IsValid(EntityManager))
*/
    [SubscribeLocalEvent]
    private void OnGraspUpgrade(Entity<HereticComponent> ent, ref HereticGraspUpgradeEvent args)
    {
        if (!_actions.TryGetActionById(ent.Owner, args.GraspAction, out var grasp))
            return;

/* Reserve: removed
        Spawn(args.Effect, args.Target);
*/
        var upgrade = EnsureComp<MansusGraspUpgradeComponent>(grasp.Value);
        foreach (var (key, value) in args.AddedComponents)
        {
            upgrade.AddedComponents[key] = value;
        }
    }
    // Reserve end

/* Reserve: removed
        var bloodQuery = GetEntityQuery<BloodstreamComponent>();

        var hasTargets = false;

        var targets = Lookup.GetEntitiesInRange<MobStateComponent>(args.Target, args.Range, LookupFlags.Dynamic);
        foreach (var (target, _) in targets)
*/
    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnMirrorJaunt(EventMirrorJaunt args)
    {
        var uid = args.Performer;
        var coords = Transform(uid).Coordinates;
        _mirrors.Clear();
        Lookup.GetEntitiesInRange(coords, args.LookupRange, _mirrors);
        if (_mirrors.Count == 0)
    // Reserve end
        {
/* Reserve: removed
            if (target == args.Performer)
                continue;

            hasTargets = true;

            _dmg.TryChangeDamage(target, args.Damage, true, origin: args.Performer);

            if (!bloodQuery.TryComp(target, out var blood))
                continue;

            _blood.TryModifyBloodLevel((target, blood), args.BloodModifyAmount);
            _blood.TryModifyBleedAmount((target, blood), blood.MaxBleedAmount);
*/
            // Reserve start: Trauma heretic
            Popup.PopupEntity(Loc.GetString("heretic-ability-fail-mirror-jaunt-no-mirrors"), uid, uid);
            return;
            // Reserve end
        }

/* Reserve: removed
        if (hasTargets)
            _aud.PlayPvs(args.Sound, args.Target);
*/
        // Reserve start: Trauma heretic
        TryPerformJaunt(uid, args, args.Polymorph);
    }

    [SubscribeLocalEvent]
    private void OnSpacePhase(EventHereticSpacePhase args)
    {
        var uid = args.Performer;

        var xform = Transform(uid);
        var mapCoords = _transform.GetMapCoordinates(uid, xform);

        if (_map.TryFindGridAt(mapCoords, out var gridUid, out var mapGrid) &&
            _map.TryGetTileRef(gridUid, mapGrid, xform.Coordinates, out var tile) &&
            (!_weather.CanWeatherAffect(gridUid, mapGrid, tile) ||
             _atmos.GetTileMixture(gridUid, xform.MapUid, tile.GridIndices)?.Pressure is
                 > Atmospherics.WarningLowPressure))
        {
            Popup.PopupEntity(Loc.GetString("heretic-ability-fail-space-phase-not-space"), uid, uid);
            return;
        }

        if (!TryPerformJaunt(uid, args, args.Polymorph))
            return;

        Spawn(args.Effect, mapCoords);
    }

    private bool TryPerformJaunt(EntityUid uid,
        BaseActionEvent args,
        ProtoId<PolymorphPrototype> polymorph)
    {
        var ourId = Prototype(args.Action)?.ID;
        if (TryComp(uid, out PolymorphedEntityComponent? morphed) && HasComp<SpectralComponent>(uid))
        {
            if (_poly.Revert((uid, morphed)) is not { } reverted)
                return false;

            if (ourId is not { } id1)
                return true;

            // Reset jaunt cooldown
            foreach (var action in _actions.GetActions(reverted))
            {
                if (Prototype(action)?.ID is { } id2 && id2 == id1)
                    _actions.StartUseDelay(action.AsNullable());
            }
        }
        else if (!TryUseAbility(args) || _poly.PolymorphEntity(uid, polymorph) == null)
            return false;

        return true;
        // Reserve end
    }
}
