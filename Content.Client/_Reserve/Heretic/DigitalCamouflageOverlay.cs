using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Content.Shared.Movement.Components;
using Content.Shared.Silicons.StationAi;
using Content.Shared.StationAi;
using Content.Goobstation.Common.Heretic;
using Content.Client._Reserve.Viewcone;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Lock;
using Content.Shared._Reserve.Heretic.Events;
using Robust.Client.Player;
using Robust.Shared.Enums;

namespace Content.Client._Reserve.Heretic;

public sealed partial class DigitalCamouflageOverlay : Overlay
{
    public override OverlaySpace Space => OverlaySpace.ScreenSpace | OverlaySpace.WorldSpaceBelowEntities;

    [Dependency] private IEyeManager _eye = default!;
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IPlayerManager _player = default!;
    private readonly SpriteVisibilitySystem _spriteVis;

    private readonly HashSet<Entity<SpriteComponent>> _hiddenEntities = new();

    public DigitalCamouflageOverlay()
    {
        IoCManager.InjectDependencies(this);

        _spriteVis = _entMan.System<SpriteVisibilitySystem>();
    }

    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        if (args.Space == OverlaySpace.ScreenSpace)
            return true;

        if (_player.LocalEntity is not { } player)
            return false;

        if (args.Viewport.Eye != _eye.CurrentEye)
            return true;

        return _entMan.HasComponent<StationAiOverlayComponent>(player) ||
               (_entMan.TryGetComponent(player, out RelayInputMoverComponent? relay) &&
                _entMan.HasComponent<StationAiVisionComponent>(relay.RelayEntity));
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (args.Space == OverlaySpace.ScreenSpace)
        {
            foreach (var ent in _hiddenEntities)
            {
                _spriteVis.UpdateVisibilityModifiers(ent, nameof(DigitalCamouflageComponent), 1f);
            }

            _hiddenEntities.Clear();
            return;
        }

        var query = _entMan.EntityQueryEnumerator<SpriteComponent>();
        while (query.MoveNext(out var uid, out var sprite))
        {
            var ev = new CanSeeOnCameraEvent(uid);
            _entMan.EventBus.RaiseLocalEvent(uid, ref ev);
            if (!ev.Cancelled)
                continue;

            _spriteVis.UpdateVisibilityModifiers(uid, nameof(DigitalCamouflageComponent), 0f);
            _hiddenEntities.Add((uid, sprite));
        }
    }
}
