using System.Buffers.Binary;
using System.Text;
using SpaceWizards.Sodium;

namespace Content.Shared._Reserve.PipelineMetrics;

public static class PipelineDigestHelper
{
    public const int DefaultHashBytes = 32;
    public const int MinBlake2BOutputBytes = 16;
    public const int MaxBlake2BOutputBytes = 64;
    public const int MaxBlake2BKeyBytes = 64;
    public const int MinHashSignatureLength = 64;

    private const int MinHashChunks = 8;
    private const int MinHashLanesPerChunk = 8;
    private const int InitialPayloadBufferBytes = 256;

    public static byte[] ComputeBlake2B(
        ReadOnlySpan<byte> data,
        ReadOnlySpan<byte> key = default,
        int outputBytes = DefaultHashBytes)
    {
        if (outputBytes is < MinBlake2BOutputBytes or > MaxBlake2BOutputBytes)
        {
            throw new ArgumentOutOfRangeException(
                nameof(outputBytes),
                outputBytes,
                $"Blake2B output length must be between {MinBlake2BOutputBytes} and {MaxBlake2BOutputBytes} bytes.");
        }

        return HashWithNormalizedKey(outputBytes, data, key);
    }

    public static string ComputeBlake2BHex(
        ReadOnlySpan<byte> data,
        ReadOnlySpan<byte> key = default,
        int outputBytes = DefaultHashBytes)
    {
        return Convert.ToHexString(ComputeBlake2B(data, key, outputBytes)).ToLowerInvariant();
    }

    public static string ComputeBlake2BHex(
        string text,
        string? key = null,
        int outputBytes = DefaultHashBytes)
    {
        if (text == null)
            throw new ArgumentException("Input text cannot be null.", nameof(text));

        var dataBytes = Encoding.UTF8.GetBytes(text);
        ReadOnlySpan<byte> keyBytes = string.IsNullOrEmpty(key)
            ? ReadOnlySpan<byte>.Empty
            : Encoding.UTF8.GetBytes(key);

        return ComputeBlake2BHex(dataBytes, keyBytes, outputBytes);
    }

    public static ulong[] ComputeMinHash64(IEnumerable<string> items, string? salt = null)
    {
        if (items == null)
            throw new ArgumentException("Items collection cannot be null.", nameof(items));

        var uniqueItems = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            if (!string.IsNullOrWhiteSpace(item))
                uniqueItems.Add(item);
        }

        if (uniqueItems.Count == 0)
            return new ulong[MinHashSignatureLength];

        var signature = new ulong[MinHashSignatureLength];
        Array.Fill(signature, ulong.MaxValue);

        var keyBytes = NormalizeSaltKey(salt);
        var payloadBuffer = new byte[1 + InitialPayloadBufferBytes];

        foreach (var item in uniqueItems)
        {
            var itemByteCount = Encoding.UTF8.GetByteCount(item);
            var payloadLen = 1 + itemByteCount;
            if (payloadLen > payloadBuffer.Length)
                payloadBuffer = new byte[payloadLen];

            var payload = payloadBuffer.AsSpan(0, payloadLen);
            Encoding.UTF8.GetBytes(item.AsSpan(), payload[1..]);

            for (var chunk = 0; chunk < MinHashChunks; chunk++)
            {
                payload[0] = (byte) chunk;
                var digest = CryptoGenericHashBlake2B.Hash(MaxBlake2BOutputBytes, payload, keyBytes);

                for (var lane = 0; lane < MinHashLanesPerChunk; lane++)
                {
                    var candidate = BinaryPrimitives.ReadUInt64LittleEndian(
                        digest.AsSpan(lane * sizeof(ulong), sizeof(ulong)));

                    var idx = chunk * MinHashLanesPerChunk + lane;
                    if (candidate < signature[idx])
                        signature[idx] = candidate;
                }
            }
        }

        return signature;
    }

    public static double EstimateJaccard(ReadOnlySpan<ulong> a, ReadOnlySpan<ulong> b)
    {
        if (a.IsEmpty || a.Length != b.Length)
            return 0d;

        if (IsAllZero(a) || IsAllZero(b))
            return 0d;

        var matches = 0;
        for (var i = 0; i < a.Length; i++)
        {
            if (a[i] == b[i])
                matches++;
        }

        return (double) matches / a.Length;
    }

    public static byte[] PackUlongsToBytes(ReadOnlySpan<ulong> values)
    {
        if (values.IsEmpty)
            return Array.Empty<byte>();

        var result = new byte[values.Length * sizeof(ulong)];
        for (var i = 0; i < values.Length; i++)
        {
            BinaryPrimitives.WriteUInt64LittleEndian(
                result.AsSpan(i * sizeof(ulong), sizeof(ulong)),
                values[i]);
        }

        return result;
    }

    public static ulong[] UnpackBytesToUlongs(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length % sizeof(ulong) != 0)
            throw new ArgumentException("Byte span length must be a multiple of 8.", nameof(bytes));

        if (bytes.IsEmpty)
            return Array.Empty<ulong>();

        var result = new ulong[bytes.Length / sizeof(ulong)];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = BinaryPrimitives.ReadUInt64LittleEndian(
                bytes.Slice(i * sizeof(ulong), sizeof(ulong)));
        }

        return result;
    }

    private static byte[] HashWithNormalizedKey(
        int outputBytes,
        ReadOnlySpan<byte> data,
        ReadOnlySpan<byte> key)
    {
        if (key.Length <= MaxBlake2BKeyBytes)
            return CryptoGenericHashBlake2B.Hash(outputBytes, data, key);

        var derivedKey = CryptoGenericHashBlake2B.Hash(DefaultHashBytes, key, ReadOnlySpan<byte>.Empty);
        return CryptoGenericHashBlake2B.Hash(outputBytes, data, derivedKey);
    }

    private static byte[] NormalizeSaltKey(string? salt)
    {
        if (string.IsNullOrEmpty(salt))
            return Array.Empty<byte>();

        var keyBytes = Encoding.UTF8.GetBytes(salt);
        return keyBytes.Length > MaxBlake2BKeyBytes
            ? CryptoGenericHashBlake2B.Hash(DefaultHashBytes, keyBytes, ReadOnlySpan<byte>.Empty)
            : keyBytes;
    }

    private static bool IsAllZero(ReadOnlySpan<ulong> values)
    {
        for (var i = 0; i < values.Length; i++)
        {
            if (values[i] != 0UL)
                return false;
        }

        return true;
    }
}
