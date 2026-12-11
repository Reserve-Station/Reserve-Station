using Robust.Client.Graphics;
using Content.Shared.Actions.Components;
using Content.Shared._Reserve.Heretic.Components;
using Content.Shared._Reserve.Waypointer;
using Content.Shared._Reserve.Waypointer.Components;
using Content.Shared._Reserve.Waypointer.Events;
using Robust.Client.Player;
using Robust.Client.Timing;
using Robust.Shared.Player;

namespace Content.Client._Reserve.Waypointer;

/// <summary>
/// The client-side system handles initializing the overlay, as well as removing and adding it depending on game actions.
/// </summary>
public sealed partial class WaypointerSystem : SharedWaypointerSystem
{
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IOverlayManager _overlay = default!;
    [Dependency] private IClientGameTiming _timing = default!;

    private WaypointerOverlay _waypointerOverlay = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ActiveWaypointerComponent, ComponentStartup>(OnAddition);
        SubscribeLocalEvent<ActiveWaypointerComponent, ComponentShutdown>(OnActiveRemoval);

        SubscribeLocalEvent<ActiveWaypointerComponent, LocalPlayerAttachedEvent>(OnPlayerAttached);
        SubscribeLocalEvent<ActiveWaypointerComponent, LocalPlayerDetachedEvent>(OnPlayerDetached);

        SubscribeLocalEvent<SimpleWaypointerComponent, ComponentStartup>(OnAddition);
        SubscribeLocalEvent<SimpleWaypointerComponent, ComponentShutdown>(OnSimpleRemoval);

        SubscribeLocalEvent<SimpleWaypointerComponent, LocalPlayerAttachedEvent>(OnPlayerAttached);
        SubscribeLocalEvent<SimpleWaypointerComponent, LocalPlayerDetachedEvent>(OnPlayerDetached);

        _waypointerOverlay = new WaypointerOverlay();
    }

    private void OnAddition(EntityUid player, ActiveWaypointerComponent comp, ref ComponentStartup args)
    {
        if (_player.LocalEntity != player)
            return;

        if (!_overlay.HasOverlay<WaypointerOverlay>())
            _overlay.AddOverlay(_waypointerOverlay);
    }

    private void OnActiveRemoval(EntityUid player, ActiveWaypointerComponent comp, ref ComponentShutdown args)
    {
        if (_player.LocalEntity != player || HasComp<SimpleWaypointerComponent>(player))
            return;

        if (_overlay.HasOverlay<WaypointerOverlay>())
            _overlay.RemoveOverlay(_waypointerOverlay);
    }

    private void OnSimpleRemoval(EntityUid player, SimpleWaypointerComponent comp, ref ComponentShutdown args)
    {
        if (_player.LocalEntity != player || HasComp<ActiveWaypointerComponent>(player))
            return;

        if (_overlay.HasOverlay<WaypointerOverlay>())
            _overlay.RemoveOverlay(_waypointerOverlay);
    }

    protected override void OnWaypointersToggled(Entity<ActionComponent> action, ref WaypointersToggledMessage args)
    {
        base.OnWaypointersToggled(action, ref args);

        if (args.IsActive)
        {
            if (!_overlay.HasOverlay<WaypointerOverlay>())
                _overlay.AddOverlay(_waypointerOverlay);
        }
        else if ((action.Comp.Container is not { } owner || !HasComp<SimpleWaypointerComponent>(owner)) &&
                 _overlay.HasOverlay<WaypointerOverlay>())
            _overlay.RemoveOverlay(_waypointerOverlay);
    }

    private void OnPlayerAttached(EntityUid player, ActiveWaypointerComponent comp, LocalPlayerAttachedEvent args)
    {
        if (!_overlay.HasOverlay<WaypointerOverlay>())
            _overlay.AddOverlay(_waypointerOverlay);
    }

    private void OnPlayerDetached(EntityUid player, ActiveWaypointerComponent comp, LocalPlayerDetachedEvent args)
    {
        if (_overlay.HasOverlay<WaypointerOverlay>())
            _overlay.RemoveOverlay(_waypointerOverlay);
    }
}
