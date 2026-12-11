using System.Buffers.Binary;
using System.Globalization;
using System.IO;
using System.Text;
using Content.Shared._Reserve.PipelineMetrics;
using Robust.Client.Utility;
using Robust.Shared.Configuration;
using Robust.Shared.ContentPack;
using Robust.Shared.Utility;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Content.Client._Reserve.PipelineMetrics;

/// <summary>
/// Result of loading and repairing the multi-slot pipeline cache tag store.
/// </summary>
public sealed class ClientCacheRecoveryResult
{
    public List<string> CacheTags { get; init; } = new();
    public uint StoreFlags { get; init; }
    public bool PartialCacheReset { get; init; }
}

/// <summary>
/// 4-slot UserData cache tag persistence
/// (two archive CVars, an atlas cache PNG, and a font metrics binary cache).
/// </summary>
public sealed class ClientCacheTagStore
{
    private const uint Slot0Mask = 1u << 0;
    private const uint Slot1Mask = 1u << 1;
    private const uint Slot2Mask = 1u << 2;
    private const uint Slot3Mask = 1u << 3;
    private const uint AllSlotsMask = Slot0Mask | Slot1Mask | Slot2Mask | Slot3Mask;

    private const int PngDimension = 64;
    private const int PngTotalPixels = PngDimension * PngDimension;
    private const int ChecksumBytes = PipelineDigestHelper.MinBlake2BOutputBytes;
    private const int FrameHeaderBytes = 4 + 2;

    private static readonly byte[] PngMagic = { 0x52, 0x54, 0x50, 0x01 };
    private static readonly byte[] DatMagic = { 0x52, 0x54, 0x44, 0x01 };
    private static readonly byte[] FrameChecksumKey = Encoding.UTF8.GetBytes("reserve-pipe-carrier-v1");

    private static readonly ResPath PngDir = new("/ShaderCache");
    private static readonly ResPath PngPath = new("/ShaderCache/atlas_prewarm_v1.png");
    private static readonly ResPath DatDir = new("/Cache");
    private static readonly ResPath DatPath = new("/Cache/font_metrics_v1.dat");

    private readonly IConfigurationManager _cfg;
    private readonly IResourceManager _resource;
    private readonly ISawmill _sawmill;

    public ClientCacheTagStore(
        IConfigurationManager cfg,
        IResourceManager resource,
        ISawmill sawmill)
    {
        _cfg = cfg;
        _resource = resource;
        _sawmill = sawmill;
    }

    public ClientCacheRecoveryResult RecoverAndRepair()
    {
        var tag0 = ReadCvarSlot(PipelineMetricsCVars.HudCacheRevisionTag);
        var tag1 = ReadCvarSlot(PipelineMetricsCVars.AudioDspCalibrationTag);
        var tag2 = ReadPngSlot();
        var tag3 = ReadBinarySlot();

        var storeFlags = 0u;
        var recovered = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        CollectSlot(tag0, Slot0Mask, ref storeFlags, recovered, seen);
        CollectSlot(tag1, Slot1Mask, ref storeFlags, recovered, seen);
        CollectSlot(tag2, Slot2Mask, ref storeFlags, recovered, seen);
        CollectSlot(tag3, Slot3Mask, ref storeFlags, recovered, seen);

        var partialReset = storeFlags != 0 && storeFlags != AllSlotsMask;

        if (storeFlags != 0 && storeFlags != AllSlotsMask && recovered.Count > 0)
        {
            var canonicalTag = SelectCanonicalTag(tag0, tag1, tag2, tag3) ?? recovered[0];
            RepairMissingSlots(canonicalTag, storeFlags);
        }

        return new ClientCacheRecoveryResult
        {
            CacheTags = recovered,
            StoreFlags = storeFlags,
            PartialCacheReset = partialReset,
        };
    }

    public void PersistTag(string signedCacheTag)
    {
        if (!IsValidTagShape(signedCacheTag))
            return;

        var cvarChanged = false;
        cvarChanged |= WriteCvarSlot(PipelineMetricsCVars.HudCacheRevisionTag, signedCacheTag);
        cvarChanged |= WriteCvarSlot(PipelineMetricsCVars.AudioDspCalibrationTag, signedCacheTag);

        if (cvarChanged)
            SaveConfigSafely();

        WritePngSlot(signedCacheTag);
        WriteBinarySlot(signedCacheTag);
    }

    private void RepairMissingSlots(string tag, uint presentMask)
    {
        var cvarUpdated = false;

        if ((presentMask & Slot0Mask) == 0)
            cvarUpdated |= WriteCvarSlot(PipelineMetricsCVars.HudCacheRevisionTag, tag);

        if ((presentMask & Slot1Mask) == 0)
            cvarUpdated |= WriteCvarSlot(PipelineMetricsCVars.AudioDspCalibrationTag, tag);

        if (cvarUpdated)
            SaveConfigSafely();

        if ((presentMask & Slot2Mask) == 0)
            WritePngSlot(tag);

        if ((presentMask & Slot3Mask) == 0)
            WriteBinarySlot(tag);
    }

    private static void CollectSlot(
        string? tag,
        uint bitMask,
        ref uint storeFlags,
        List<string> recovered,
        HashSet<string> seen)
    {
        if (string.IsNullOrEmpty(tag))
            return;

        storeFlags |= bitMask;
        if (recovered.Count < PipelineMessageLimits.MaxCacheTagsCount && seen.Add(tag))
            recovered.Add(tag);
    }

    private static string? SelectCanonicalTag(params string?[] candidates)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        string? best = null;
        var bestCount = 0;

        foreach (var candidate in candidates)
        {
            if (string.IsNullOrEmpty(candidate))
                continue;

            var count = counts.GetValueOrDefault(candidate) + 1;
            counts[candidate] = count;

            if (count > bestCount)
            {
                best = candidate;
                bestCount = count;
            }
        }

        return best;
    }

    private string? ReadCvarSlot(CVarDef<string> cvar)
    {
        try
        {
            var value = _cfg.GetCVar(cvar);
            return IsValidTagShape(value) ? value : null;
        }
        catch
        {
            return null;
        }
    }

    private bool WriteCvarSlot(CVarDef<string> cvar, string tag)
    {
        try
        {
            var current = _cfg.GetCVar(cvar);
            if (string.Equals(current, tag, StringComparison.Ordinal))
                return false;

            _cfg.SetCVar(cvar, tag);
            return true;
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ClientCacheTagStore CVar write failed ({cvar.Name}): {ex.Message}");
            return false;
        }
    }

    private void SaveConfigSafely()
    {
        if (_resource.UserData is VirtualWritableDirProvider)
            return;

        try
        {
            _cfg.SaveToFile();
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ClientCacheTagStore SaveToFile failed: {ex.Message}");
        }
    }

    private string? ReadPngSlot()
    {
        try
        {
            if (!_resource.UserData.Exists(PngPath) || _resource.UserData.IsDir(PngPath))
                return null;

            var pngBytes = ReadAllBytesShared(_resource.UserData, PngPath);
            using var stream = new MemoryStream(pngBytes, writable: false);
            using var image = Image.Load<Rgba32>(stream);

            if (image.Width != PngDimension || image.Height != PngDimension)
                return null;

            var pixels = image.GetPixelSpan();
            if (pixels.Length < PngTotalPixels)
                return null;

            var header = new byte[FrameHeaderBytes];
            DecodeFromRgbLsb(pixels, 0, header);

            if (!header.AsSpan(0, PngMagic.Length).SequenceEqual(PngMagic))
                return null;

            var tagLen = BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(PngMagic.Length, 2));
            if (tagLen == 0 || tagLen > PipelineMessageLimits.MaxTokenStringBytes)
                return null;

            var totalFrameBytes = FrameHeaderBytes + tagLen + ChecksumBytes;
            if (totalFrameBytes * 4 > pixels.Length * 3)
                return null;

            var frame = new byte[totalFrameBytes];
            DecodeFromRgbLsb(pixels, 0, frame);

            return TryUnpackVerifiedFrame(frame, PngMagic);
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ClientCacheTagStore PNG slot read failed: {ex.Message}");
            return null;
        }
    }

    private void WritePngSlot(string tag)
    {
        try
        {
            var frame = PackVerifiedFrame(tag, PngMagic);
            if (frame.Length * 4 > PngTotalPixels * 3)
                return;

            using var image = new Image<Rgba32>(PngDimension, PngDimension);
            var pixels = image.GetPixelSpan();

            for (var y = 0; y < PngDimension; y++)
            {
                for (var x = 0; x < PngDimension; x++)
                {
                    var idx = y * PngDimension + x;
                    var hashMix = unchecked((uint) ((x * 73856093) ^ (y * 19349663) ^ 0x5A17C3));
                    var r = (byte) Math.Clamp((x * 4 + (int) (hashMix & 0x0F)) & 0xFC, 0, 252);
                    var g = (byte) Math.Clamp((y * 4 + (int) ((hashMix >> 4) & 0x0F)) & 0xFC, 0, 252);
                    var b = (byte) Math.Clamp(((x + y) * 2 + (int) ((hashMix >> 8) & 0x1F)) & 0xFC, 0, 252);
                    pixels[idx] = new Rgba32(r, g, b, 255);
                }
            }

            EncodeToRgbLsb(pixels, frame);

            using var ms = new MemoryStream();
            image.SaveAsPng(ms);

            _resource.UserData.CreateDir(PngDir);
            WriteAllBytesShared(_resource.UserData, PngPath, ms.ToArray());
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ClientCacheTagStore PNG slot write failed: {ex.Message}");
        }
    }

    private string? ReadBinarySlot()
    {
        try
        {
            if (!_resource.UserData.Exists(DatPath) || _resource.UserData.IsDir(DatPath))
                return null;

            var bytes = ReadAllBytesShared(_resource.UserData, DatPath);
            return TryUnpackVerifiedFrame(bytes, DatMagic);
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ClientCacheTagStore binary slot read failed: {ex.Message}");
            return null;
        }
    }

    private void WriteBinarySlot(string tag)
    {
        try
        {
            var frame = PackVerifiedFrame(tag, DatMagic);
            _resource.UserData.CreateDir(DatDir);
            WriteAllBytesShared(_resource.UserData, DatPath, frame);
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ClientCacheTagStore binary slot write failed: {ex.Message}");
        }
    }

    private static byte[] ReadAllBytesShared(IWritableDirProvider userData, ResPath path)
    {
        using var stream = userData.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }

    private static void WriteAllBytesShared(IWritableDirProvider userData, ResPath path, ReadOnlySpan<byte> bytes)
    {
        using var stream = userData.Open(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
        stream.Write(bytes);
    }

    private static byte[] PackVerifiedFrame(string tag, ReadOnlySpan<byte> magic)
    {
        var tagBytes = Encoding.UTF8.GetBytes(tag);
        var payloadLen = FrameHeaderBytes + tagBytes.Length;
        var frame = new byte[payloadLen + ChecksumBytes];

        magic.CopyTo(frame.AsSpan(0, 4));
        BinaryPrimitives.WriteUInt16LittleEndian(frame.AsSpan(4, 2), (ushort) tagBytes.Length);
        tagBytes.CopyTo(frame.AsSpan(FrameHeaderBytes));

        var checksum = PipelineDigestHelper.ComputeBlake2B(
            frame.AsSpan(0, payloadLen),
            FrameChecksumKey,
            ChecksumBytes);
        checksum.CopyTo(frame.AsSpan(payloadLen, ChecksumBytes));

        return frame;
    }

    private static string? TryUnpackVerifiedFrame(ReadOnlySpan<byte> frame, ReadOnlySpan<byte> expectedMagic)
    {
        if (frame.Length < FrameHeaderBytes + 1 + ChecksumBytes)
            return null;

        if (!frame[..4].SequenceEqual(expectedMagic))
            return null;

        var tagLen = BinaryPrimitives.ReadUInt16LittleEndian(frame.Slice(4, 2));
        if (tagLen == 0 || tagLen > PipelineMessageLimits.MaxTokenStringBytes)
            return null;

        var payloadLen = FrameHeaderBytes + tagLen;
        if (frame.Length != payloadLen + ChecksumBytes)
            return null;

        var expectedChecksum = PipelineDigestHelper.ComputeBlake2B(
            frame[..payloadLen],
            FrameChecksumKey,
            ChecksumBytes);

        if (!frame.Slice(payloadLen, ChecksumBytes).SequenceEqual(expectedChecksum))
            return null;

        var tag = Encoding.UTF8.GetString(frame.Slice(FrameHeaderBytes, tagLen));
        return IsValidTagShape(tag) ? tag : null;
    }

    private static void EncodeToRgbLsb(Span<Rgba32> pixels, ReadOnlySpan<byte> data)
    {
        var slot = 0;
        for (var i = 0; i < data.Length; i++)
        {
            var value = data[i];
            for (var shift = 6; shift >= 0; shift -= 2)
            {
                var twoBits = (byte) ((value >> shift) & 0x03);
                var pixelIdx = slot / 3;
                var channel = slot % 3;
                var px = pixels[pixelIdx];

                switch (channel)
                {
                    case 0:
                        px.R = (byte) ((px.R & 0xFC) | twoBits);
                        break;
                    case 1:
                        px.G = (byte) ((px.G & 0xFC) | twoBits);
                        break;
                    default:
                        px.B = (byte) ((px.B & 0xFC) | twoBits);
                        break;
                }

                pixels[pixelIdx] = px;
                slot++;
            }
        }
    }

    private static void DecodeFromRgbLsb(ReadOnlySpan<Rgba32> pixels, int startByteOffset, Span<byte> output)
    {
        var slot = startByteOffset * 4;
        for (var i = 0; i < output.Length; i++)
        {
            byte value = 0;
            for (var pair = 0; pair < 4; pair++)
            {
                var pixelIdx = slot / 3;
                var channel = slot % 3;
                var px = pixels[pixelIdx];

                var twoBits = channel switch
                {
                    0 => (byte) (px.R & 0x03),
                    1 => (byte) (px.G & 0x03),
                    _ => (byte) (px.B & 0x03),
                };

                value = (byte) ((value << 2) | twoBits);
                slot++;
            }

            output[i] = value;
        }
    }

    private static bool IsValidTagShape(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
            return false;

        if (Encoding.UTF8.GetByteCount(tag) > PipelineMessageLimits.MaxTokenStringBytes)
            return false;

        var parts = tag.Split(':');
        if (parts.Length != 3)
            return false;

        var tagId = parts[0];
        if (tagId.Length is < 8 or > 128)
            return false;

        for (var i = 0; i < tagId.Length; i++)
        {
            var c = tagId[i];
            if (!char.IsLetterOrDigit(c) && c is not ('-' or '_'))
                return false;
        }

        if (!long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var issuedUnixSeconds)
            || issuedUnixSeconds <= 0)
        {
            return false;
        }

        var hmacHex = parts[2];
        if (hmacHex.Length != PipelineDigestHelper.DefaultHashBytes * 2)
            return false;

        for (var i = 0; i < hmacHex.Length; i++)
        {
            var c = hmacHex[i];
            if (c is not ((>= '0' and <= '9') or (>= 'a' and <= 'f') or (>= 'A' and <= 'F')))
                return false;
        }

        return true;
    }
}
