using System.Numerics;
using Content.Client.Resources;
using Content.Shared._Reserve.Borer;
using Robust.Client.Graphics;
using Robust.Client.GameObjects;
using Robust.Shared.Utility;
using Robust.Client.Player;
using Robust.Client.ResourceManagement;
using Robust.Shared.Enums;

namespace Content.Client._Reserve.Borer;

public sealed class BorerOverlaySystem : EntitySystem
{
    [Dependency] private readonly IOverlayManager _overlays = default!;
    [Dependency] private readonly IPlayerManager _player = default!;
    [Dependency] private readonly IResourceCache _resources = default!;

    public override void Initialize()
    {
        base.Initialize();
        _overlays.AddOverlay(new BorerOverlay(EntityManager, _player, _resources));
    }

    public override void Shutdown()
    {
        _overlays.RemoveOverlay<BorerOverlay>();
        base.Shutdown();
    }
}

public sealed class BorerOverlay : Overlay
{
    private readonly IEntityManager _entities;
    private readonly IPlayerManager _player;
    private readonly Font _font;
    private readonly Texture _background;
    public override OverlaySpace Space => OverlaySpace.ScreenSpace;

    public BorerOverlay(IEntityManager entities, IPlayerManager player, IResourceCache resources)
    {
        _entities = entities;
        _player = player;
        _font = resources.GetFont("/Fonts/Boxfont-round/Boxfont Round.ttf", 24);
        _background = entities.EntitySysManager.GetEntitySystem<SpriteSystem>().Frame0(new SpriteSpecifier.Rsi(new ResPath("/Textures/_Reserve/Borer/borer.rsi"), "action_inject"));
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (args.ViewportControl == null
            || !_entities.TryGetComponent(_player.LocalEntity, out ReserveBorerComponent? borer)
            || borer.Controlling)
            return;

        var bounds = args.ViewportBounds;
        var pos = new Vector2(bounds.Left + bounds.Width / 2f - 64, bounds.Bottom - 70);
        args.ScreenHandle.DrawTextureRect(_background, UIBox2.FromDimensions(pos, new Vector2(48, 48)));
        args.ScreenHandle.DrawString(_font, pos + new Vector2(54, 15), borer.Points.ToString(), Color.LimeGreen);
    }
}
