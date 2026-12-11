using Content.Shared._Reserve.CCCVars;
using Robust.Client.Graphics;
using Robust.Shared.Configuration;

namespace Content.Client._Funkystation.WallStains.Systems;

public sealed partial class WallStainOverlaySystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = null!; // Reserve: inject IConfigurationManager
    [Dependency] private IOverlayManager _overlayManager = null!;

    private WallStainOverlay _overlay = null!;

    public override void Initialize()
    {
        base.Initialize();

        _overlay = new WallStainOverlay();
        Subs.CVar(_cfg, CCCVars.GraphicsWallStains, OnWallStainsChanged, true); // Reserve: toggle wall stains via CVar
    }

    // Reserve start: wall stains CVar toggle
    private void OnWallStainsChanged(bool enabled)
    {
        if (enabled)
        {
            if (!_overlayManager.HasOverlay<WallStainOverlay>())
                _overlayManager.AddOverlay(_overlay);
        }
        else
        {
            if (_overlayManager.HasOverlay<WallStainOverlay>())
                _overlayManager.RemoveOverlay(_overlay);
            _overlay.ClearResources();
        }
    }
    // Reserve end

    public override void Shutdown()
    {
        base.Shutdown();
        _overlayManager.RemoveOverlay<WallStainOverlay>();
        _overlay.Dispose(); // Reserve: dispose overlay resources on shutdown
    }
}
