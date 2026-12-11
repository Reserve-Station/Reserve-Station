using System.Globalization;
using System.Text;
using Content.Shared._Reserve.PipelineMetrics;
using Robust.Client.Audio;
using Robust.Client.Graphics;
using Robust.Client.Input;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace Content.Client._Reserve.PipelineMetrics;

/// <summary>
/// Snapshot of client runtime capability, audio, display, locale, and input layout metrics.
/// </summary>
public sealed class ClientEnvMetricsSnapshot
{
    public ulong[] FontSetMinHash { get; init; } = Array.Empty<ulong>();
    public int FontCount { get; init; }
    public string CustomFontsDigest { get; init; } = string.Empty;
    public List<string> AudioDeviceDigests { get; init; } = new();
    public string DefaultAudioDigest { get; init; } = string.Empty;
    public string DisplayTopologyDigest { get; init; } = string.Empty;
    public int DisplayCount { get; init; }
    public int PrimaryWidth { get; init; }
    public int PrimaryHeight { get; init; }
    public int PrimaryRefresh { get; init; }
    public int ProcessorCount { get; init; }
    public long TimerFrequency { get; init; }
    public string Culture { get; init; } = string.Empty;
    public string UiCulture { get; init; } = string.Empty;
    public int UtcOffsetMinutes { get; init; }
    public long ClientUtcUnixMs { get; init; }
    public string InputLayoutDigest { get; init; } = string.Empty;
}

/// <summary>
/// Collects normalized font, audio, display, timer, locale, and keyboard layout digests.
/// </summary>
public sealed class ClientEnvMetricsCollector
{
    private static readonly string[] CoreFontFamilyPrefixes =
    {
        "arial",
        "bahnschrift",
        "calibri",
        "cambria",
        "candara",
        "cantarell",
        "comic",
        "consola",
        "constantia",
        "corbel",
        "courier",
        "dejavu",
        "ebrima",
        "franklin",
        "freesans",
        "freeserif",
        "freemono",
        "gabriola",
        "gadugi",
        "georgia",
        "helvetica",
        "impact",
        "inkfree",
        "javanese",
        "leelawadee",
        "liberation",
        "lucida",
        "malgun",
        "marlett",
        "menlo",
        "microsoft",
        "mingliu",
        "monaco",
        "mongolian",
        "msgothic",
        "mvboli",
        "myanmar",
        "nirmala",
        "notomono",
        "notosans",
        "notoserif",
        "palatino",
        "segoe",
        "sfpro",
        "simsun",
        "sitka",
        "sylfaen",
        "symbol",
        "tahoma",
        "times",
        "trebuchet",
        "ubuntu",
        "verdana",
        "webdings",
        "wingdings",
        "yugothic",
        "yumincho",
    };

    private static readonly Keyboard.Key[] RepresentativeLayoutKeys =
    {
        Keyboard.Key.Q,
        Keyboard.Key.W,
        Keyboard.Key.E,
        Keyboard.Key.R,
        Keyboard.Key.T,
        Keyboard.Key.Y,
        Keyboard.Key.A,
        Keyboard.Key.S,
        Keyboard.Key.D,
        Keyboard.Key.F,
        Keyboard.Key.Z,
        Keyboard.Key.X,
        Keyboard.Key.C,
        Keyboard.Key.V,
        Keyboard.Key.SemiColon,
        Keyboard.Key.Apostrophe,
        Keyboard.Key.Comma,
        Keyboard.Key.Period,
        Keyboard.Key.Slash,
        Keyboard.Key.LBracket,
        Keyboard.Key.RBracket,
        Keyboard.Key.BackSlash,
        Keyboard.Key.Minus,
        Keyboard.Key.Equal,
        Keyboard.Key.Tilde,
        Keyboard.Key.World1,
    };

    private readonly ISystemFontManager _systemFonts;
    private readonly IAudioManager _audio;
    private readonly IClyde _clyde;
    private readonly IInputManager _input;
    private readonly ISawmill _sawmill;

    public ClientEnvMetricsCollector(
        ISystemFontManager systemFonts,
        IAudioManager audio,
        IClyde clyde,
        IInputManager input,
        ISawmill sawmill)
    {
        _systemFonts = systemFonts;
        _audio = audio;
        _clyde = clyde;
        _input = input;
        _sawmill = sawmill;
    }

    public ClientEnvMetricsSnapshot Collect(string salt)
    {
        var (fontsMinHash, fontCount, customFontsDigest) = CollectSystemFonts(salt);
        var (audioDeviceDigests, defaultAudioDigest) = CollectAudioDevices(salt);
        var (displayTopologyDigest, displayCount, primaryW, primaryH, primaryHz) =
            CollectDisplays(salt);
        var inputLayoutDigest = CollectInputLayoutDigest(salt);

        var culture = TruncateUtf8(CultureInfo.CurrentCulture.Name, PipelineMessageLimits.MaxTagStringBytes);
        var uiCulture = TruncateUtf8(CultureInfo.CurrentUICulture.Name, PipelineMessageLimits.MaxTagStringBytes);

        return new ClientEnvMetricsSnapshot
        {
            FontSetMinHash = fontsMinHash,
            FontCount = fontCount,
            CustomFontsDigest = customFontsDigest,
            AudioDeviceDigests = audioDeviceDigests,
            DefaultAudioDigest = defaultAudioDigest,
            DisplayTopologyDigest = displayTopologyDigest,
            DisplayCount = displayCount,
            PrimaryWidth = primaryW,
            PrimaryHeight = primaryH,
            PrimaryRefresh = primaryHz,
            ProcessorCount = Environment.ProcessorCount,
            TimerFrequency = Stopwatch.Frequency,
            Culture = culture,
            UiCulture = uiCulture,
            UtcOffsetMinutes = (int) Math.Round(DateTimeOffset.Now.Offset.TotalMinutes),
            ClientUtcUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            InputLayoutDigest = inputLayoutDigest,
        };
    }

    private (ulong[] MinHash, int Count, string CustomDigest) CollectSystemFonts(string salt)
    {
        try
        {
            if (!_systemFonts.IsSupported)
                return (new ulong[PipelineDigestHelper.MinHashSignatureLength], 0, string.Empty);

            var sortedNames = new SortedSet<string>(StringComparer.Ordinal);
            var customNames = new SortedSet<string>(StringComparer.Ordinal);

            foreach (var face in _systemFonts.SystemFontFaces)
            {
                var psName = face.PostscriptName;
                if (string.IsNullOrWhiteSpace(psName))
                    continue;

                var trimmed = psName.Trim();
                sortedNames.Add(trimmed);

                if (!IsCoreFont(trimmed))
                    customNames.Add(trimmed);
            }

            if (sortedNames.Count == 0)
                return (new ulong[PipelineDigestHelper.MinHashSignatureLength], 0, string.Empty);

            var minHash = PipelineDigestHelper.ComputeMinHash64(sortedNames, salt);
            var customDigest = customNames.Count == 0
                ? string.Empty
                : PipelineDigestHelper.ComputeBlake2BHex(string.Join('\n', customNames), salt);

            return (minHash, sortedNames.Count, customDigest);
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ClientEnvMetricsCollector font scan failed: {ex.Message}");
            return (new ulong[PipelineDigestHelper.MinHashSignatureLength], 0, string.Empty);
        }
    }

    private static bool IsCoreFont(string postscriptName)
    {
        var normalized = new StringBuilder(postscriptName.Length);
        foreach (var ch in postscriptName)
        {
            if (char.IsLetterOrDigit(ch))
                normalized.Append(char.ToLowerInvariant(ch));
        }

        var compact = normalized.ToString();
        foreach (var prefix in CoreFontFamilyPrefixes)
        {
            if (compact.StartsWith(prefix, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private (List<string> DeviceDigests, string DefaultDigest) CollectAudioDevices(string salt)
    {
        var deviceDigests = new List<string>();
        var defaultDigest = string.Empty;

        try
        {
            var normalizedDevices = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var raw in _audio.GetAudioDevices())
            {
                var normalized = NormalizeDeviceName(raw);
                if (!string.IsNullOrEmpty(normalized))
                    normalizedDevices.Add(normalized);
            }

            foreach (var dev in normalizedDevices)
            {
                if (deviceDigests.Count >= PipelineMessageLimits.MaxAudioDevicesCount)
                    break;

                deviceDigests.Add(PipelineDigestHelper.ComputeBlake2BHex(dev, salt));
            }

            var defaultDevice = NormalizeDeviceName(_audio.GetDefaultAudioDevice());
            if (!string.IsNullOrEmpty(defaultDevice))
                defaultDigest = PipelineDigestHelper.ComputeBlake2BHex(defaultDevice, salt);
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ClientEnvMetricsCollector audio scan failed: {ex.Message}");
        }

        return (deviceDigests, defaultDigest);
    }

    private static string NormalizeDeviceName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return string.Empty;

        return name.Trim().ToLowerInvariant();
    }

    private (string TopologyDigest, int Count, int PrimaryW, int PrimaryH, int PrimaryHz)
        CollectDisplays(string salt)
    {
        try
        {
            var monitors = new List<IClydeMonitor>();
            foreach (var mon in _clyde.EnumerateMonitors())
            {
                monitors.Add(mon);
            }

            if (monitors.Count == 0)
                return (string.Empty, 0, 0, 0, 0);

            IClydeMonitor? mainMonitor = null;
            try
            {
                mainMonitor = _clyde.GetMainWindowMonitor();
            }
            catch
            {
                // Windowing may be unavailable in headless runs.
            }

            var primary = mainMonitor ?? monitors[0];
            var displayLines = new List<string>(monitors.Count);

            foreach (var mon in monitors)
            {
                var modes = new SortedSet<string>(StringComparer.Ordinal);
                foreach (var vm in mon.VideoModes)
                {
                    modes.Add($"{vm.Width}x{vm.Height}@{vm.RefreshRate}:{vm.RedBits}{vm.GreenBits}{vm.BlueBits}");
                }

                var modesDigest = modes.Count == 0
                    ? string.Empty
                    : PipelineDigestHelper.ComputeBlake2BHex(string.Join(';', modes), salt);

                var monitorName = mon.Name?.Trim() ?? string.Empty;
                displayLines.Add($"{monitorName}|{mon.Size.X}x{mon.Size.Y}@{mon.RefreshRate}|{modesDigest}");
            }

            displayLines.Sort(StringComparer.Ordinal);
            var topologyDigest = PipelineDigestHelper.ComputeBlake2BHex(string.Join('\n', displayLines), salt);

            return (
                topologyDigest,
                monitors.Count,
                primary.Size.X,
                primary.Size.Y,
                primary.RefreshRate);
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ClientEnvMetricsCollector display scan failed: {ex.Message}");
            return (string.Empty, 0, 0, 0, 0);
        }
    }

    private string CollectInputLayoutDigest(string salt)
    {
        try
        {
            var pairs = new List<string>(RepresentativeLayoutKeys.Length);
            var anyNonEmpty = false;

            foreach (var key in RepresentativeLayoutKeys)
            {
                var keyName = _input.GetKeyName(key);
                if (!string.IsNullOrEmpty(keyName))
                    anyNonEmpty = true;

                pairs.Add($"{(int) key}:{keyName}");
            }

            if (!anyNonEmpty)
                return string.Empty;

            return PipelineDigestHelper.ComputeBlake2BHex(string.Join('|', pairs), salt);
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ClientEnvMetricsCollector key layout scan failed: {ex.Message}");
            return string.Empty;
        }
    }

    private static string TruncateUtf8(string value, int maxBytes)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        if (Encoding.UTF8.GetByteCount(value) <= maxBytes)
            return value;

        var builder = new StringBuilder();
        var bytes = 0;
        foreach (var rune in value.EnumerateRunes())
        {
            var runeBytes = rune.Utf8SequenceLength;
            if (bytes + runeBytes > maxBytes)
                break;

            builder.Append(rune.ToString());
            bytes += runeBytes;
        }

        return builder.ToString();
    }
}
