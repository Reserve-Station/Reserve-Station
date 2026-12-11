using System.Linq;
using Content.Shared.Whitelist;
using JetBrains.Annotations;
using Content.Shared._Reserve.Waypointer;
using Content.Shared._Reserve.Waypointer.Components;
using Robust.Server.GameStates;
using Robust.Server.Player;
using Robust.Shared.Map.Components;
using Robust.Shared.Player;

using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.Waypointer;

/// <summary>
/// This handles the PVSOverrides for the Waypointer System.
/// </summary>
public sealed partial class WaypointerSystem : SharedWaypointerSystem
{
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private PvsOverrideSystem _pvsOverride = default!;
    [Dependency] private EntityWhitelistSystem _whitelist = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ActiveWaypointerComponent, ComponentInit>(OnAddition);
        SubscribeLocalEvent<ActiveWaypointerComponent, ComponentRemove>(OnRemoval);

        SubscribeLocalEvent<WaypointerTrackableComponent, ComponentInit>(OnTrackableInit);
        SubscribeLocalEvent<WaypointerTrackableComponent, MapUidChangedEvent>(OnTrackableMapChanged);

        SubscribeLocalEvent<ActiveWaypointerComponent, PlayerAttachedEvent>(OnPlayerAttached);
        SubscribeLocalEvent<ActiveWaypointerComponent, PlayerDetachedEvent>(OnPlayerDetached);

        SubscribeLocalEvent<ActiveWaypointerComponent, MapUidChangedEvent>(OnMapChanged);
    }

    private void OnAddition(Entity<ActiveWaypointerComponent> player, ref ComponentInit args)
    {
        _actions.AddAction(player, ref player.Comp.ActionEntity, player.Comp.ActionProtoId);
    }

    private void OnRemoval(Entity<ActiveWaypointerComponent> player, ref ComponentRemove args)
    {
        _actions.RemoveAction(player.Owner, player.Comp.ActionEntity);
    }

    private void OnTrackableInit(Entity<WaypointerTrackableComponent> trackable, ref ComponentInit args)
    {
        UpdateTrackableOverrides(trackable);
    }

    private void OnTrackableMapChanged(Entity<WaypointerTrackableComponent> trackable, ref MapUidChangedEvent args)
    {
        UpdateTrackableOverrides(trackable);
    }

    private void UpdateTrackableOverrides(Entity<WaypointerTrackableComponent> trackable)
    {
        // This might be a bit confusing, but I think this is the cheapest way to refresh overrides for new trackables.
        // I'll explain:
        // This gets all possible waypointers in the game.
        var waypointers = ProtoMan.GetInstances<WaypointerPrototype>();
        // This will hold all waypointers that need their overrides to be refreshed because this trackable spawned or moved maps.
        var waypointersToOverride = new HashSet<ProtoId<WaypointerPrototype>>();

        // Now, we iterate through each waypointer
        foreach (var waypointer in waypointers.Values)
        {
            if (waypointer.TrackedComponents.Count == 0
                || !_whitelist.CheckBoth(trackable, blacklist: waypointer.Blacklist, whitelist: waypointer.Whitelist))
                continue;

            // Require all tracked components to match CompRegistryQueryEnumerator semantics.
            var matchesAll = true;
            foreach (var trackedComponent in waypointer.TrackedComponents.Values)
            {
                if (!HasComp(trackable, trackedComponent.Component.GetType()))
                {
                    matchesAll = false;
                    break;
                }
            }

            if (matchesAll)
                waypointersToOverride.Add(new ProtoId<WaypointerPrototype>(waypointer.ID));
        }

        // We get this for a check later.
        var trackXform = Transform(trackable);

        // Now we get every entity that has an active waypointer
        var waypointerQuery = AllEntityQuery<ActiveWaypointerComponent, ActorComponent>();
        // We iterate through them
        while (waypointerQuery.MoveNext(out var player, out var waypointerComp, out var actorComp))
        {
            // No need to override if they don't have any waypointers.
            if (waypointerComp.WaypointerProtoIds == null)
                continue;

            var canTrack = waypointerComp.WaypointerProtoIds.Keys.Any(waypointersToOverride.Contains);
            if (!canTrack)
                continue;

            var playerXform = Transform(player);
            if (trackXform.MapID == playerXform.MapID)
                _pvsOverride.AddSessionOverride(trackable, actorComp.PlayerSession);
            else
                _pvsOverride.RemoveSessionOverride(trackable, actorComp.PlayerSession);
        }
    }

    private void OnPlayerAttached(Entity<ActiveWaypointerComponent> player, ref PlayerAttachedEvent args)
    {
        if (player.Comp.WaypointerProtoIds == null)
            return;

        AddOverrides(player, player.Comp.WaypointerProtoIds.Keys.ToHashSet());
    }

    private void OnPlayerDetached(Entity<ActiveWaypointerComponent> player, ref PlayerDetachedEvent args)
    {
        if (player.Comp.WaypointerProtoIds == null)
            return;

        RemoveOverrides(player, player.Comp.WaypointerProtoIds.Keys.ToHashSet());
    }

    private void OnMapChanged(Entity<ActiveWaypointerComponent> player, ref MapUidChangedEvent args)
    {
        // Since we only override PVS on entities on the same map, if the person switches maps, they'll need new overrides.
        RefreshOverrides(player);
    }

    /// <summary>
    /// Refreshes the Waypointer PVS Overiddes for an entity if they are controlled by a player.
    /// </summary>
    /// <param name="player">The entity to have their overrides refreshed.</param>
    [PublicAPI]
    public void RefreshOverrides(Entity<ActiveWaypointerComponent> player)
    {
        if (player.Comp.WaypointerProtoIds == null)
            return;

        RemoveOverrides(player, player.Comp.WaypointerProtoIds.Keys.ToHashSet());
        AddOverrides(player, player.Comp.WaypointerProtoIds.Keys.ToHashSet());
    }

    protected override void AddOverrides(EntityUid player, HashSet<ProtoId<WaypointerPrototype>> waypointers)
    {
        if (!_player.TryGetSessionByEntity(player, out var session))
            return;

        var playerXform = Transform(player);

        foreach (var waypointerProtoId in waypointers)
        {
            if (!ProtoMan.Resolve(waypointerProtoId, out var prototype))
                continue;

            var waypointQuery = EntityManager.CompRegistryQueryEnumerator(prototype.TrackedComponents);
            while (waypointQuery.MoveNext(out var target))
            {
                // Grids somehow already work, so we exclude them. No idea why. But I fear messing with them.
                if (HasComp<MapGridComponent>(target)
                    // If it doesn't have the trackable component either, it doesn't work.
                    || !HasComp<WaypointerTrackableComponent>(target)
                    // Check if the target fails/passes the whitelist/blacklist.
                    || !_whitelist.CheckBoth(target, whitelist: prototype.Whitelist, blacklist: prototype.Blacklist))
                    continue;

                var targetXform = Transform(target);

                // Check if they're in the same Map. If not, don't override.
                if (targetXform.MapID == playerXform.MapID)
                    _pvsOverride.AddSessionOverride(target, session);
            }
        }
    }

    protected override void RemoveOverrides(EntityUid player, HashSet<ProtoId<WaypointerPrototype>> waypointers)
    {
        if (!_player.TryGetSessionByEntity(player, out var session))
            return;

        foreach (var waypointerProtoId in waypointers)
        {
            if (!ProtoMan.Resolve(waypointerProtoId, out var prototype))
                continue;

            var waypointQuery = EntityManager.CompRegistryQueryEnumerator(prototype.TrackedComponents);
            while (waypointQuery.MoveNext(out var target))
            {
                // Grids somehow already work, so we exclude them. No idea why. But I fear messing with them.
                if (HasComp<MapGridComponent>(target))
                    continue;

                _pvsOverride.RemoveSessionOverride(target, session);
            }
        }
    }
}
