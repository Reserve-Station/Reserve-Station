using Robust.Client.Graphics;
using Content.Shared._Reserve.Heretic.Systems.PathSpecific.Lock;

namespace Content.Client._Reserve.Heretic.Systems;

public sealed partial class DigitalCamouflageSystem : SharedDigitalCamouflageSystem
{
    [Dependency] private IOverlayManager _overlay = default!;

    public override void Initialize()
    {
        base.Initialize();

        _overlay.AddOverlay(new DigitalCamouflageOverlay());
    }

    public override void Shutdown()
    {
        base.Shutdown();

        _overlay.RemoveOverlay<DigitalCamouflageOverlay>();
    }
}
