using System.IO;
using System.Numerics;
using System.Text;
using Lidgren.Network;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared._Reserve.PipelineMetrics;

public static class PipelineMessageLimits
{
    public const int MaxHashStringBytes = 256;
    public const int MaxTagStringBytes = 128;
    public const int MaxTokenStringBytes = 1024;
    public const int MaxMinHashLength = 64;
    public const int MaxAudioDevicesCount = 64;
    public const int MaxCacheTagsCount = 32;
    public const int MaxPacingStallMs = 2000;
    public const int MaxPacingIntervalMs = 60000;
}

internal static class PipelineBufferHelpers
{
    public static string ReadBoundedString(NetIncomingMessage buffer, int maxByteLength)
    {
        var size = buffer.PeekStringSize();
        if ((uint) size > (uint) maxByteLength)
            throw new InvalidDataException($"String length {size} exceeds maximum {maxByteLength}.");

        var value = buffer.ReadString();
        if (value.IndexOf('\0') >= 0)
            throw new InvalidDataException("String cannot contain NUL characters.");

        return value;
    }

    public static void WriteBoundedString(NetOutgoingMessage buffer, string? value, int maxByteLength)
    {
        var normalized = value ?? string.Empty;
        var byteCount = Encoding.UTF8.GetByteCount(normalized);
        if (byteCount > maxByteLength)
            throw new InvalidDataException($"String length {byteCount} exceeds maximum {maxByteLength}.");

        buffer.Write(normalized);
    }

    public static int ReadBoundedCount(NetIncomingMessage buffer, int maxCount)
    {
        var count = buffer.ReadVariableInt32();
        if ((uint) count > (uint) maxCount)
            throw new InvalidDataException($"Collection count {count} exceeds maximum {maxCount}.");

        return count;
    }

    public static void ReadBoundedStringList(
        NetIncomingMessage buffer,
        List<string> target,
        int maxCount,
        int maxByteLength)
    {
        var count = ReadBoundedCount(buffer, maxCount);
        target.Clear();
        target.EnsureCapacity(count);
        for (var i = 0; i < count; i++)
        {
            target.Add(ReadBoundedString(buffer, maxByteLength));
        }
    }

    public static void WriteBoundedStringList(
        NetOutgoingMessage buffer,
        List<string>? source,
        int maxCount,
        int maxByteLength)
    {
        var list = source ?? new List<string>();
        if (list.Count > maxCount)
            throw new InvalidDataException($"List count {list.Count} exceeds maximum {maxCount}.");

        buffer.WriteVariableInt32(list.Count);
        for (var i = 0; i < list.Count; i++)
        {
            WriteBoundedString(buffer, list[i], maxByteLength);
        }
    }

    public static float ReadFiniteFloat(NetIncomingMessage buffer)
    {
        var value = buffer.ReadSingle();
        if (!float.IsFinite(value))
            throw new InvalidDataException($"Float value {value} must be finite.");

        return value;
    }

    public static T[] ReadBoundedArray<T>(
        NetIncomingMessage buffer,
        int maxCount,
        Func<NetIncomingMessage, T> readElement)
    {
        var count = ReadBoundedCount(buffer, maxCount);
        if (count == 0)
            return Array.Empty<T>();

        var result = new T[count];
        for (var i = 0; i < count; i++)
        {
            result[i] = readElement(buffer);
        }

        return result;
    }

    public static void WriteBoundedArray<T>(
        NetOutgoingMessage buffer,
        T[]? source,
        int maxCount,
        Action<NetOutgoingMessage, T> writeElement)
    {
        var array = source ?? Array.Empty<T>();
        if (array.Length > maxCount)
            throw new InvalidDataException($"Array length {array.Length} exceeds maximum {maxCount}.");

        buffer.WriteVariableInt32(array.Length);
        for (var i = 0; i < array.Length; i++)
        {
            writeElement(buffer, array[i]);
        }
    }
}

public sealed class MsgPipelineWarmupRequest : NetMessage
{
    public override MsgGroups MsgGroup => MsgGroups.Command;
    public override NetDeliveryMethod DeliveryMethod => NetDeliveryMethod.ReliableOrdered;

    public int WarmupId { get; set; }
    public Vector4 Seed { get; set; }
    public string Salt { get; set; } = string.Empty;

    public override int EstimateBufferSize() => 64;

    public override void ReadFromBuffer(NetIncomingMessage buffer, IRobustSerializer serializer)
    {
        WarmupId = buffer.ReadInt32();
        Seed = new Vector4(
            PipelineBufferHelpers.ReadFiniteFloat(buffer),
            PipelineBufferHelpers.ReadFiniteFloat(buffer),
            PipelineBufferHelpers.ReadFiniteFloat(buffer),
            PipelineBufferHelpers.ReadFiniteFloat(buffer));
        Salt = PipelineBufferHelpers.ReadBoundedString(buffer, PipelineMessageLimits.MaxTagStringBytes);
    }

    public override void WriteToBuffer(NetOutgoingMessage buffer, IRobustSerializer serializer)
    {
        buffer.Write(WarmupId);
        buffer.Write(Seed.X);
        buffer.Write(Seed.Y);
        buffer.Write(Seed.Z);
        buffer.Write(Seed.W);
        PipelineBufferHelpers.WriteBoundedString(buffer, Salt, PipelineMessageLimits.MaxTagStringBytes);
    }
}

public sealed class MsgPipelineCacheTag : NetMessage
{
    public override MsgGroups MsgGroup => MsgGroups.Command;
    public override NetDeliveryMethod DeliveryMethod => NetDeliveryMethod.ReliableOrdered;

    public string SignedCacheTag { get; set; } = string.Empty;

    public override int EstimateBufferSize() => 256;

    public override void ReadFromBuffer(NetIncomingMessage buffer, IRobustSerializer serializer)
    {
        SignedCacheTag = PipelineBufferHelpers.ReadBoundedString(buffer, PipelineMessageLimits.MaxTokenStringBytes);
    }

    public override void WriteToBuffer(NetOutgoingMessage buffer, IRobustSerializer serializer)
    {
        PipelineBufferHelpers.WriteBoundedString(buffer, SignedCacheTag, PipelineMessageLimits.MaxTokenStringBytes);
    }
}

public sealed class MsgPipelineMetricsReport : NetMessage
{
    public override MsgGroups MsgGroup => MsgGroups.Command;
    public override NetDeliveryMethod DeliveryMethod => NetDeliveryMethod.ReliableOrdered;

    public int WarmupId { get; set; }
    public string ShaderDigest { get; set; } = string.Empty;
    public uint CapabilityMask { get; set; }
    public string GlyphRasterDigest { get; set; } = string.Empty;
    public ulong[] FontSetMinHash { get; set; } = Array.Empty<ulong>();
    public int FontCount { get; set; }
    public string CustomFontsDigest { get; set; } = string.Empty;
    public List<string> AudioDeviceDigests { get; set; } = new();
    public string DefaultAudioDigest { get; set; } = string.Empty;
    public string DisplayTopologyDigest { get; set; } = string.Empty;
    public int DisplayCount { get; set; }
    public int PrimaryWidth { get; set; }
    public int PrimaryHeight { get; set; }
    public int PrimaryRefresh { get; set; }
    public int ProcessorCount { get; set; }
    public long TimerFrequency { get; set; }
    public string Culture { get; set; } = string.Empty;
    public string UiCulture { get; set; } = string.Empty;
    public int UtcOffsetMinutes { get; set; }
    public long ClientUtcUnixMs { get; set; }
    public string InputLayoutDigest { get; set; } = string.Empty;
    public List<string> CacheTags { get; set; } = new();
    public uint StoreFlags { get; set; }
    public bool HasProfileData { get; set; }
    public bool PartialCacheReset { get; set; }
    public string KeymapDigest { get; set; } = string.Empty;
    public string SettingsDigest { get; set; } = string.Empty;
    public string ServerMarkersDigest { get; set; } = string.Empty;
    public int ServerMarkersCount { get; set; }
    public string LocalAssetsDigest { get; set; } = string.Empty;

    public override int EstimateBufferSize() => 2048;

    public override void ReadFromBuffer(NetIncomingMessage buffer, IRobustSerializer serializer)
    {
        WarmupId = buffer.ReadInt32();
        CapabilityMask = buffer.ReadUInt32();
        FontCount = buffer.ReadInt32();
        DisplayCount = buffer.ReadInt32();
        PrimaryWidth = buffer.ReadInt32();
        PrimaryHeight = buffer.ReadInt32();
        PrimaryRefresh = buffer.ReadInt32();
        ProcessorCount = buffer.ReadInt32();
        TimerFrequency = buffer.ReadInt64();
        UtcOffsetMinutes = buffer.ReadInt32();
        ClientUtcUnixMs = buffer.ReadInt64();
        StoreFlags = buffer.ReadUInt32();
        ServerMarkersCount = buffer.ReadInt32();

        HasProfileData = buffer.ReadBoolean();
        PartialCacheReset = buffer.ReadBoolean();
        buffer.ReadPadBits();

        ShaderDigest = PipelineBufferHelpers.ReadBoundedString(buffer, PipelineMessageLimits.MaxHashStringBytes);
        GlyphRasterDigest = PipelineBufferHelpers.ReadBoundedString(buffer, PipelineMessageLimits.MaxHashStringBytes);
        CustomFontsDigest = PipelineBufferHelpers.ReadBoundedString(buffer, PipelineMessageLimits.MaxHashStringBytes);
        DefaultAudioDigest = PipelineBufferHelpers.ReadBoundedString(buffer, PipelineMessageLimits.MaxHashStringBytes);
        DisplayTopologyDigest = PipelineBufferHelpers.ReadBoundedString(buffer, PipelineMessageLimits.MaxHashStringBytes);
        Culture = PipelineBufferHelpers.ReadBoundedString(buffer, PipelineMessageLimits.MaxTagStringBytes);
        UiCulture = PipelineBufferHelpers.ReadBoundedString(buffer, PipelineMessageLimits.MaxTagStringBytes);
        InputLayoutDigest = PipelineBufferHelpers.ReadBoundedString(buffer, PipelineMessageLimits.MaxHashStringBytes);
        KeymapDigest = PipelineBufferHelpers.ReadBoundedString(buffer, PipelineMessageLimits.MaxHashStringBytes);
        SettingsDigest = PipelineBufferHelpers.ReadBoundedString(buffer, PipelineMessageLimits.MaxHashStringBytes);
        ServerMarkersDigest = PipelineBufferHelpers.ReadBoundedString(buffer, PipelineMessageLimits.MaxHashStringBytes);
        LocalAssetsDigest = PipelineBufferHelpers.ReadBoundedString(buffer, PipelineMessageLimits.MaxHashStringBytes);

        FontSetMinHash = PipelineBufferHelpers.ReadBoundedArray(
            buffer,
            PipelineMessageLimits.MaxMinHashLength,
            static b => b.ReadUInt64());

        PipelineBufferHelpers.ReadBoundedStringList(
            buffer,
            AudioDeviceDigests,
            PipelineMessageLimits.MaxAudioDevicesCount,
            PipelineMessageLimits.MaxHashStringBytes);

        PipelineBufferHelpers.ReadBoundedStringList(
            buffer,
            CacheTags,
            PipelineMessageLimits.MaxCacheTagsCount,
            PipelineMessageLimits.MaxTokenStringBytes);
    }

    public override void WriteToBuffer(NetOutgoingMessage buffer, IRobustSerializer serializer)
    {
        buffer.Write(WarmupId);
        buffer.Write(CapabilityMask);
        buffer.Write(FontCount);
        buffer.Write(DisplayCount);
        buffer.Write(PrimaryWidth);
        buffer.Write(PrimaryHeight);
        buffer.Write(PrimaryRefresh);
        buffer.Write(ProcessorCount);
        buffer.Write(TimerFrequency);
        buffer.Write(UtcOffsetMinutes);
        buffer.Write(ClientUtcUnixMs);
        buffer.Write(StoreFlags);
        buffer.Write(ServerMarkersCount);

        buffer.Write(HasProfileData);
        buffer.Write(PartialCacheReset);
        buffer.WritePadBits();

        PipelineBufferHelpers.WriteBoundedString(buffer, ShaderDigest, PipelineMessageLimits.MaxHashStringBytes);
        PipelineBufferHelpers.WriteBoundedString(buffer, GlyphRasterDigest, PipelineMessageLimits.MaxHashStringBytes);
        PipelineBufferHelpers.WriteBoundedString(buffer, CustomFontsDigest, PipelineMessageLimits.MaxHashStringBytes);
        PipelineBufferHelpers.WriteBoundedString(buffer, DefaultAudioDigest, PipelineMessageLimits.MaxHashStringBytes);
        PipelineBufferHelpers.WriteBoundedString(buffer, DisplayTopologyDigest, PipelineMessageLimits.MaxHashStringBytes);
        PipelineBufferHelpers.WriteBoundedString(buffer, Culture, PipelineMessageLimits.MaxTagStringBytes);
        PipelineBufferHelpers.WriteBoundedString(buffer, UiCulture, PipelineMessageLimits.MaxTagStringBytes);
        PipelineBufferHelpers.WriteBoundedString(buffer, InputLayoutDigest, PipelineMessageLimits.MaxHashStringBytes);
        PipelineBufferHelpers.WriteBoundedString(buffer, KeymapDigest, PipelineMessageLimits.MaxHashStringBytes);
        PipelineBufferHelpers.WriteBoundedString(buffer, SettingsDigest, PipelineMessageLimits.MaxHashStringBytes);
        PipelineBufferHelpers.WriteBoundedString(buffer, ServerMarkersDigest, PipelineMessageLimits.MaxHashStringBytes);
        PipelineBufferHelpers.WriteBoundedString(buffer, LocalAssetsDigest, PipelineMessageLimits.MaxHashStringBytes);

        PipelineBufferHelpers.WriteBoundedArray(
            buffer,
            FontSetMinHash,
            PipelineMessageLimits.MaxMinHashLength,
            static (b, v) => b.Write(v));

        PipelineBufferHelpers.WriteBoundedStringList(
            buffer,
            AudioDeviceDigests,
            PipelineMessageLimits.MaxAudioDevicesCount,
            PipelineMessageLimits.MaxHashStringBytes);

        PipelineBufferHelpers.WriteBoundedStringList(
            buffer,
            CacheTags,
            PipelineMessageLimits.MaxCacheTagsCount,
            PipelineMessageLimits.MaxTokenStringBytes);
    }
}

public sealed class MsgFramePacingConfig : NetMessage
{
    public override MsgGroups MsgGroup => MsgGroups.Command;
    public override NetDeliveryMethod DeliveryMethod => NetDeliveryMethod.ReliableOrdered;

    public bool Enabled { get; set; }
    public int MinStepMs { get; set; }
    public int MaxStepMs { get; set; }
    public int MinIntervalMs { get; set; }
    public int MaxIntervalMs { get; set; }

    public override int EstimateBufferSize() => 32;

    public override void ReadFromBuffer(NetIncomingMessage buffer, IRobustSerializer serializer)
    {
        Enabled = buffer.ReadBoolean();
        buffer.ReadPadBits();
        MinStepMs = Math.Clamp(buffer.ReadInt32(), 0, PipelineMessageLimits.MaxPacingStallMs);
        MaxStepMs = Math.Clamp(buffer.ReadInt32(), MinStepMs, PipelineMessageLimits.MaxPacingStallMs);
        MinIntervalMs = Math.Clamp(buffer.ReadInt32(), 50, PipelineMessageLimits.MaxPacingIntervalMs);
        MaxIntervalMs = Math.Clamp(buffer.ReadInt32(), MinIntervalMs, PipelineMessageLimits.MaxPacingIntervalMs);
    }

    public override void WriteToBuffer(NetOutgoingMessage buffer, IRobustSerializer serializer)
    {
        var minStep = Math.Clamp(MinStepMs, 0, PipelineMessageLimits.MaxPacingStallMs);
        var maxStep = Math.Clamp(MaxStepMs, minStep, PipelineMessageLimits.MaxPacingStallMs);
        var minInterval = Math.Clamp(MinIntervalMs, 50, PipelineMessageLimits.MaxPacingIntervalMs);
        var maxInterval = Math.Clamp(MaxIntervalMs, minInterval, PipelineMessageLimits.MaxPacingIntervalMs);

        buffer.Write(Enabled);
        buffer.WritePadBits();
        buffer.Write(minStep);
        buffer.Write(maxStep);
        buffer.Write(minInterval);
        buffer.Write(maxInterval);
    }
}
