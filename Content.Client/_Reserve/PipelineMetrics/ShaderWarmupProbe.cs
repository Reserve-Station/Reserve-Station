using System.Numerics;
using System.Text;
using Content.Shared._Reserve.PipelineMetrics;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.Utility;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;
using SixLabors.ImageSharp.PixelFormats;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace Content.Client._Reserve.PipelineMetrics;

/// <summary>
/// Result of offscreen shader warmup and glyph raster diagnostics.
/// </summary>
public readonly record struct ShaderWarmupResult(
    string ShaderDigest,
    uint CapabilityMask,
    string GlyphRasterDigest);

/// <summary>
/// Runs offscreen shader warmup, float render-target capability checks,
/// and glyph rasterization via a hidden UI control.
/// </summary>
public sealed class ShaderWarmupProbe
{
    public const string WarmupShaderPrototypeId = "ReservePipelineWarmup";
    public const string WarmupGlyphSample = "Reserve-ЖЩЭЁßΩ≈";
    private const string FallbackFontPath = "/EngineFonts/NotoSans/NotoSans-Regular.ttf";

    private const uint CapDerivativesBit = 1u << 0;
    private const uint CapFloatTexturesBit = 1u << 1;
    private const uint CapSrgbBit = 1u << 2;
    private const uint CapUniformBuffersBit = 1u << 3;
    private const uint CapFloatRenderTargetBit = 1u << 4;
    private const uint CapSoftwareFallbackBit = 1u << 5;

    private const float WarmupFallbackTimeoutSeconds = 1.5f;
    private const double SoftwareFallbackThresholdMs = 50.0;

    private static readonly string[] PreferredSystemFontPostscriptNames =
    {
        "ArialMT",
        "DejaVuSans",
        "LiberationSans",
        "NotoSans-Regular",
        "SegoeUI",
        "Ubuntu",
    };

    private readonly IClyde _clyde;
    private readonly IPrototypeManager _prototypes;
    private readonly IResourceCache _resourceCache;
    private readonly ISystemFontManager _systemFonts;
    private readonly IUserInterfaceManager _ui;
    private readonly ISawmill _sawmill;

    private PipelineWarmupControl? _control;
    private PendingWarmup? _activeWarmup;
    private Font? _cachedFont;
    private bool _fontResolved;
    private bool _shaderWarmedUp;

    public ShaderWarmupProbe(
        IClyde clyde,
        IPrototypeManager prototypes,
        IResourceCache resourceCache,
        ISystemFontManager systemFonts,
        IUserInterfaceManager ui,
        ISawmill sawmill)
    {
        _clyde = clyde;
        _prototypes = prototypes;
        _resourceCache = resourceCache;
        _systemFonts = systemFonts;
        _ui = ui;
        _sawmill = sawmill;
    }

    public void Initialize()
    {
        if (_control != null)
            return;

        _control = new PipelineWarmupControl(this)
        {
            Name = "PipelineWarmupControl",
            MouseFilter = Control.MouseFilterMode.Ignore,
            Visible = false,
        };

        _ui.RootControl.AddChild(_control);
    }

    public void Shutdown()
    {
        CancelActiveWarmup();
        if (_cachedFont is IDisposable disposableFont)
            disposableFont.Dispose();
        _cachedFont = null;
        _fontResolved = false;
        _shaderWarmedUp = false;

        if (_control != null)
        {
            _control.Orphan();
            _control.Dispose();
            _control = null;
        }
    }

    public void CancelPending()
    {
        CancelActiveWarmup();
    }

    public void QueueWarmup(
        int warmupId,
        Vector4 seed,
        string salt,
        Action<int, ShaderWarmupResult> onCompleted)
    {
        CancelActiveWarmup();

        var saltBytes = string.IsNullOrEmpty(salt)
            ? Array.Empty<byte>()
            : Encoding.UTF8.GetBytes(salt);

        _activeWarmup = new PendingWarmup(
            warmupId,
            seed,
            saltBytes,
            Stopwatch.GetTimestamp(),
            onCompleted);

        if (_control == null)
        {
            CompleteActiveWarmupWithFallback();
            return;
        }

        _control.Visible = true;
    }

    public void FrameUpdate()
    {
        var warmup = _activeWarmup;
        if (warmup == null || warmup.Cancelled || warmup.Completed)
            return;

        var elapsedSeconds = (double) (Stopwatch.GetTimestamp() - warmup.QueuedTimestamp) / Stopwatch.Frequency;
        if (elapsedSeconds >= WarmupFallbackTimeoutSeconds)
        {
            CompleteActiveWarmupWithFallback();
        }
    }

    private void CancelActiveWarmup()
    {
        var warmup = _activeWarmup;
        if (warmup != null)
        {
            warmup.Cancelled = true;
            _activeWarmup = null;
        }

        if (_control != null)
            _control.Visible = false;
    }

    private void CompleteActiveWarmupWithFallback()
    {
        var warmup = _activeWarmup;
        if (warmup == null || warmup.Cancelled || warmup.Completed)
            return;

        warmup.Cancelled = true;
        warmup.Completed = true;
        _activeWarmup = null;
        if (_control != null)
            _control.Visible = false;

        warmup.OnCompleted(warmup.WarmupId, BuildWarmupResult(warmup));
    }

    private void ExecuteWarmupInDraw(DrawingHandleScreen handle)
    {
        var warmup = _activeWarmup;
        if (warmup == null || warmup.Cancelled || warmup.Completed || warmup.DrawDispatched)
        {
            if (_control != null)
                _control.Visible = false;
            return;
        }

        warmup.DrawDispatched = true;
        if (_control != null)
            _control.Visible = false;

        try
        {
            QueueShaderWarmup(handle, warmup);
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ShaderWarmupProbe shader pass skipped/failed: {ex.Message}");
        }

        try
        {
            QueueFloatRenderTargetCheck(handle, warmup);
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ShaderWarmupProbe float FBO check failed: {ex.Message}");
        }

        try
        {
            QueueGlyphRasterCheck(handle, warmup);
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ShaderWarmupProbe glyph pass skipped/failed: {ex.Message}");
        }

        warmup.DispatchFinished = true;
        TryCompleteWarmup(warmup);
    }

    private void TryCompleteWarmup(PendingWarmup warmup)
    {
        if (warmup.Cancelled || warmup.Completed || !warmup.DispatchFinished || warmup.PendingCallbacks > 0)
            return;

        warmup.Completed = true;
        if (ReferenceEquals(_activeWarmup, warmup))
            _activeWarmup = null;

        warmup.OnCompleted(warmup.WarmupId, BuildWarmupResult(warmup));
    }

    private static ShaderWarmupResult BuildWarmupResult(PendingWarmup warmup)
    {
        if (!warmup.HasRenderedPixels)
            return new ShaderWarmupResult(string.Empty, 0u, warmup.GlyphRasterDigest);

        var capMask = warmup.RawCapMask;
        if (warmup.FloatFboSupported)
            capMask |= CapFloatRenderTargetBit;

        if ((capMask & CapDerivativesBit) == 0 ||
            (capMask & CapUniformBuffersBit) == 0 ||
            (capMask & CapFloatRenderTargetBit) == 0 ||
            warmup.ShaderDrawMs >= SoftwareFallbackThresholdMs)
        {
            capMask |= CapSoftwareFallbackBit;
        }

        return new ShaderWarmupResult(warmup.ShaderDigest, capMask, warmup.GlyphRasterDigest);
    }

    private void QueueShaderWarmup(DrawingHandleScreen handle, PendingWarmup warmup)
    {
        if (!_prototypes.TryIndex<ShaderPrototype>(WarmupShaderPrototypeId, out var shaderProto))
            return;

        using var shader = shaderProto.InstanceUnique();
        shader.SetParameter("seed", warmup.Seed);

        if (!_shaderWarmedUp)
        {
            using var warmupRt = _clyde.CreateRenderTarget(
                new Vector2i(16, 16),
                new RenderTargetFormatParameters(RenderTargetColorFormat.Rgba8),
                name: "pipe_warmup_0");

            handle.RenderInRenderTarget(
                warmupRt,
                () =>
                {
                    handle.UseShader(shader);
                    handle.DrawRect(new UIBox2(0, 0, 16, 16), Color.White);
                    handle.UseShader(null);
                },
                Color.Transparent);

            _shaderWarmedUp = true;
        }

        var startTicks = Stopwatch.GetTimestamp();

        using var rt = _clyde.CreateRenderTarget(
            new Vector2i(64, 64),
            new RenderTargetFormatParameters(RenderTargetColorFormat.Rgba8),
            name: "pipe_gpu_0");

        handle.RenderInRenderTarget(
            rt,
            () =>
            {
                handle.UseShader(shader);
                handle.DrawRect(new UIBox2(0, 0, 64, 64), Color.White);
                handle.UseShader(null);
            },
            Color.Transparent);

        warmup.ShaderDrawMs = (double) (Stopwatch.GetTimestamp() - startTicks) * 1000.0 / Stopwatch.Frequency;

        warmup.PendingCallbacks++;
        try
        {
            rt.CopyPixelsToMemory<Rgba32>(image =>
            {
                if (warmup.Cancelled || warmup.Completed)
                    return;

                warmup.PendingCallbacks--;
                try
                {
                    var pixels = image.GetPixelSpan();
                    if (TryPackPixelsIfNonZero(pixels, out var rawBytes))
                    {
                        warmup.HasRenderedPixels = true;

                        var capMask = 0u;
                        var capPixel = pixels[0];
                        if (capPixel.R >= 128)
                            capMask |= CapDerivativesBit;
                        if (capPixel.G >= 128)
                            capMask |= CapFloatTexturesBit;
                        if (capPixel.B >= 128)
                            capMask |= CapSrgbBit;
                        if (capPixel.A >= 128)
                            capMask |= CapUniformBuffersBit;

                        warmup.RawCapMask = capMask;
                        warmup.ShaderDigest = PipelineDigestHelper.ComputeBlake2BHex(rawBytes, warmup.SaltBytes);
                    }
                }
                catch (Exception ex)
                {
                    _sawmill.Debug($"ShaderWarmupProbe readback failed: {ex.Message}");
                }

                TryCompleteWarmup(warmup);
            });
        }
        catch
        {
            if (!warmup.Cancelled && !warmup.Completed)
                warmup.PendingCallbacks--;
            throw;
        }
    }

    private void QueueFloatRenderTargetCheck(DrawingHandleScreen handle, PendingWarmup warmup)
    {
        using var floatRt = _clyde.CreateRenderTarget(
            new Vector2i(4, 4),
            new RenderTargetFormatParameters(RenderTargetColorFormat.Rgba16F),
            name: "pipe_f16");

        using var checkRt = _clyde.CreateRenderTarget(
            new Vector2i(4, 4),
            new RenderTargetFormatParameters(RenderTargetColorFormat.Rgba8),
            name: "pipe_f16_chk");

        handle.RenderInRenderTarget(
            floatRt,
            () => handle.DrawRect(new UIBox2(0, 0, 4, 4), new Color(4.0f, 0f, 0f, 1.0f)),
            Color.Transparent);

        handle.RenderInRenderTarget(
            checkRt,
            () => handle.DrawTextureRect(floatRt.Texture, new UIBox2(0, 0, 4, 4), new Color(0.25f, 0f, 0f, 1.0f)),
            Color.Black);

        warmup.PendingCallbacks++;
        try
        {
            checkRt.CopyPixelsToMemory<Rgba32>(image =>
            {
                if (warmup.Cancelled || warmup.Completed)
                    return;

                warmup.PendingCallbacks--;
                try
                {
                    var pixels = image.GetPixelSpan();
                    if (pixels.Length > 0 && pixels[0].R >= 192)
                        warmup.FloatFboSupported = true;
                }
                catch (Exception ex)
                {
                    _sawmill.Debug($"ShaderWarmupProbe float FBO readback failed: {ex.Message}");
                }

                TryCompleteWarmup(warmup);
            });
        }
        catch
        {
            if (!warmup.Cancelled && !warmup.Completed)
                warmup.PendingCallbacks--;
            throw;
        }
    }

    private void QueueGlyphRasterCheck(DrawingHandleScreen handle, PendingWarmup warmup)
    {
        var font = ResolveDeterministicFont();
        if (font == null)
            return;

        using var glyphRt = _clyde.CreateRenderTarget(
            new Vector2i(192, 32),
            new RenderTargetFormatParameters(RenderTargetColorFormat.Rgba8),
            name: "pipe_glyph");

        handle.RenderInRenderTarget(
            glyphRt,
            () => handle.DrawString(font, new Vector2(4f, 4f), WarmupGlyphSample, Color.White),
            Color.Transparent);

        warmup.PendingCallbacks++;
        try
        {
            glyphRt.CopyPixelsToMemory<Rgba32>(image =>
            {
                if (warmup.Cancelled || warmup.Completed)
                    return;

                warmup.PendingCallbacks--;
                try
                {
                    var pixels = image.GetPixelSpan();
                    if (TryPackPixelsIfNonZero(pixels, out var rawBytes, requireNonZeroRgb: true))
                        warmup.GlyphRasterDigest = PipelineDigestHelper.ComputeBlake2BHex(rawBytes, warmup.SaltBytes);
                }
                catch (Exception ex)
                {
                    _sawmill.Debug($"ShaderWarmupProbe glyph readback failed: {ex.Message}");
                }

                TryCompleteWarmup(warmup);
            });
        }
        catch
        {
            if (!warmup.Cancelled && !warmup.Completed)
                warmup.PendingCallbacks--;
            throw;
        }
    }

    private Font? ResolveDeterministicFont()
    {
        if (_fontResolved)
            return _cachedFont;

        _fontResolved = true;

        try
        {
            if (_systemFonts.IsSupported)
            {
                var faces = new List<ISystemFontFace>();
                foreach (var face in _systemFonts.SystemFontFaces)
                {
                    if (!string.IsNullOrWhiteSpace(face.PostscriptName))
                        faces.Add(face);
                }

                faces.Sort(static (a, b) => string.CompareOrdinal(a.PostscriptName, b.PostscriptName));

                foreach (var preferred in PreferredSystemFontPostscriptNames)
                {
                    foreach (var face in faces)
                    {
                        if (!string.Equals(face.PostscriptName, preferred, StringComparison.OrdinalIgnoreCase))
                            continue;

                        if (TryLoadSystemFont(face, out var loaded))
                        {
                            _cachedFont = loaded;
                            return _cachedFont;
                        }
                    }
                }

                foreach (var face in faces)
                {
                    if (face.Weight == FontWeight.Normal &&
                        face.Slant == FontSlant.Normal &&
                        !IsLikelySymbolFont(face.PostscriptName) &&
                        TryLoadSystemFont(face, out var loaded))
                    {
                        _cachedFont = loaded;
                        return _cachedFont;
                    }
                }

                foreach (var face in faces)
                {
                    if (!IsLikelySymbolFont(face.PostscriptName) &&
                        TryLoadSystemFont(face, out var loaded))
                    {
                        _cachedFont = loaded;
                        return _cachedFont;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ShaderWarmupProbe system font lookup failed: {ex.Message}");
        }

        try
        {
            if (_resourceCache.TryGetResource<FontResource>(FallbackFontPath, out var fontRes))
            {
                _cachedFont = new VectorFont(fontRes, 16);
                return _cachedFont;
            }
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ShaderWarmupProbe fallback font load failed: {ex.Message}");
        }

        return null;
    }

    private static bool IsLikelySymbolFont(string postscriptName)
    {
        return postscriptName.Contains("wingding", StringComparison.OrdinalIgnoreCase)
               || postscriptName.Contains("webding", StringComparison.OrdinalIgnoreCase)
               || postscriptName.Contains("symbol", StringComparison.OrdinalIgnoreCase)
               || postscriptName.Contains("marlett", StringComparison.OrdinalIgnoreCase)
               || postscriptName.Contains("mdl2", StringComparison.OrdinalIgnoreCase)
               || postscriptName.Contains("emoji", StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryLoadSystemFont(ISystemFontFace face, out Font? font)
    {
        try
        {
            font = face.Load(16);
            return font != null;
        }
        catch
        {
            font = null;
            return false;
        }
    }

    private static bool TryPackPixelsIfNonZero(
        ReadOnlySpan<Rgba32> pixels,
        out byte[] rawBytes,
        bool requireNonZeroRgb = false)
    {
        if (pixels.IsEmpty)
        {
            rawBytes = Array.Empty<byte>();
            return false;
        }

        rawBytes = new byte[pixels.Length * 4];
        var anyNonZero = false;

        for (var i = 0; i < pixels.Length; i++)
        {
            var px = pixels[i];
            var offset = i * 4;
            rawBytes[offset] = px.R;
            rawBytes[offset + 1] = px.G;
            rawBytes[offset + 2] = px.B;
            rawBytes[offset + 3] = px.A;

            var nonZero = requireNonZeroRgb
                ? (px.R | px.G | px.B) != 0
                : (px.R | px.G | px.B | px.A) != 0;
            if (nonZero)
                anyNonZero = true;
        }

        return anyNonZero;
    }

    private sealed class PendingWarmup
    {
        public readonly int WarmupId;
        public readonly Vector4 Seed;
        public readonly byte[] SaltBytes;
        public readonly long QueuedTimestamp;
        public readonly Action<int, ShaderWarmupResult> OnCompleted;

        public bool DrawDispatched;
        public bool DispatchFinished;
        public bool Cancelled;
        public bool Completed;
        public int PendingCallbacks;

        public bool HasRenderedPixels;
        public string ShaderDigest = string.Empty;
        public uint RawCapMask;
        public double ShaderDrawMs;
        public bool FloatFboSupported;
        public string GlyphRasterDigest = string.Empty;

        public PendingWarmup(
            int warmupId,
            Vector4 seed,
            byte[] saltBytes,
            long queuedTimestamp,
            Action<int, ShaderWarmupResult> onCompleted)
        {
            WarmupId = warmupId;
            Seed = seed;
            SaltBytes = saltBytes;
            QueuedTimestamp = queuedTimestamp;
            OnCompleted = onCompleted;
        }
    }

    private sealed class PipelineWarmupControl : Control
    {
        private readonly ShaderWarmupProbe _owner;

        public PipelineWarmupControl(ShaderWarmupProbe owner)
        {
            _owner = owner;
        }

        protected override void Draw(DrawingHandleScreen handle)
        {
            base.Draw(handle);
            _owner.ExecuteWarmupInDraw(handle);
        }
    }
}
