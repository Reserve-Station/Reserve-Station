// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Graphics;
using Robust.Client.Graphics;
using Robust.Shared;
using Robust.Shared.Configuration;
using Robust.Shared.Enums;

namespace Content.Client.Light;

/// <summary>
/// Essentially handles blurring for content-side light overlays.
/// </summary>
public sealed class LightBlurOverlay : Overlay
{
    public override OverlaySpace Space => OverlaySpace.BeforeLighting;

    [Dependency] private readonly IClyde _clyde = default!;
    [Dependency] private readonly IConfigurationManager _cfg = default!; // Reserve: inject IConfigurationManager
    [Dependency] private readonly IOverlayManager _overlay = default!;

    public const int ContentZIndex = TileEmissionOverlay.ContentZIndex + 1;

    private readonly OverlayResourceCache<CachedResources> _resources = new();
    private bool _blurEnabled; // Reserve: track light.blur CVar

    public LightBlurOverlay()
    {
        IoCManager.InjectDependencies(this);
        ZIndex = ContentZIndex;
        _cfg.OnValueChanged(CVars.LightBlur, OnLightBlurChanged, true); // Reserve: track light.blur CVar
    }

    // Reserve start: skip blur pass when light.blur is false
    private void OnLightBlurChanged(bool enabled)
    {
        _blurEnabled = enabled;
        if (!enabled)
            _resources.Dispose();
    }

    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        return _blurEnabled && args.Viewport.Eye != null;
    }
    // Reserve end

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (args.Viewport.Eye == null)
            return;

        var beforeOverlay = _overlay.GetOverlay<BeforeLightTargetOverlay>();
        var beforeLightRes = beforeOverlay.GetCachedForViewport(args.Viewport);
        var res = _resources.GetForViewport(args.Viewport, static _ => new CachedResources());

        var size = beforeLightRes.EnlargedLightTarget.Size;

        if (res.BlurTarget?.Size != size)
        {
            res.BlurTarget = _clyde
                .CreateRenderTarget(size, new RenderTargetFormatParameters(RenderTargetColorFormat.Rgba8Srgb), name: "enlarged-light-blur");
        }

        var target = beforeLightRes.EnlargedLightTarget;
        // Yeah that's all this does keep walkin.
        _clyde.BlurRenderTarget(args.Viewport, target, res.BlurTarget, args.Viewport.Eye, 14f * 5f);
    }

    protected override void DisposeBehavior()
    {
        _cfg.UnsubValueChanged(CVars.LightBlur, OnLightBlurChanged); // Reserve: unsubscribe light.blur CVar
        _resources.Dispose();

        base.DisposeBehavior();
    }

    private sealed class CachedResources : IDisposable
    {
        public IRenderTarget? BlurTarget;

        public void Dispose()
        {
            BlurTarget?.Dispose();
        }
    }
}
