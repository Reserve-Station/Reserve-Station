// SPDX-FileCopyrightText: 2026 echonyte/echotry
// SPDX-FileCopyrightText: 2026 Reserve Station
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.IO;
using System.Text;
using System.Threading;
using Robust.Shared.Maths;
using SixLabors.ImageSharp.PixelFormats;

namespace Content.Client._Reserve.Guidebook;

public readonly record struct DecodedGifFrame(Rgba32[] Pixels, float DelaySeconds);

public readonly record struct DecodedGif(int Width, int Height, IReadOnlyList<DecodedGifFrame> Frames);

public static class GifDecoder
{
    private const byte BlockExtension = 0x21;
    private const byte BlockImageDescriptor = 0x2C;
    private const byte BlockTrailer = 0x3B;
    private const byte ExtensionGraphicControl = 0xF9;
    private const int MaxLzwTableSize = 4096;
    private const long MaxDecodedBytes = 128L * 1024 * 1024;

    private static readonly int[] InterlaceStartRow = [0, 4, 2, 1];
    private static readonly int[] InterlaceRowStep = [8, 8, 4, 2];

    private struct GraphicControlState
    {
        public int DisposalMethod;
        public bool HasTransparency;
        public byte TransparentColorIndex;
        public float DelaySeconds;

        public static GraphicControlState Default => new()
        {
            DelaySeconds = 0.1f,
        };
    }

    public static Vector2i ReadSize(byte[] data)
    {
        if (data.Length < 10)
            throw new InvalidDataException("Stream is too short to be a valid GIF.");

        var header = Encoding.ASCII.GetString(data, 0, 6);
        if (header != "GIF87a" && header != "GIF89a")
            throw new InvalidDataException($"Unsupported GIF header: '{header}'.");

        var width = data[6] | (data[7] << 8);
        var height = data[8] | (data[9] << 8);
        if (width == 0 || height == 0)
            throw new InvalidDataException($"Invalid GIF dimensions: {width}x{height}.");

        if ((long) width * height * 4 > MaxDecodedBytes)
            throw new InvalidDataException($"GIF decoded size exceeds {MaxDecodedBytes / (1024 * 1024)} MB limit.");

        return new Vector2i(width, height);
    }

    public static DecodedGif Decode(byte[] data, CancellationToken token = default)
    {
        var size = ReadSize(data);
        var pos = 10;

        var packed = ReadByte(data, ref pos);
        pos += 2;

        var hasGlobalColorTable = (packed & 0x80) != 0;
        var globalColorTableSize = 1 << ((packed & 0x07) + 1);
        var globalColorTable = hasGlobalColorTable ? ReadColorTable(data, ref pos, globalColorTableSize) : null;

        var pixelCount = (long) size.X * size.Y;
        var frameBytes = pixelCount * 4;

        var canvas = new Rgba32[(int) pixelCount];
        var previousCanvas = new Rgba32[(int) pixelCount];
        long totalBytes = 0;
        var frames = new List<DecodedGifFrame>();
        var gce = GraphicControlState.Default;

        while (pos < data.Length)
        {
            token.ThrowIfCancellationRequested();
            var blockId = ReadByte(data, ref pos);
            if (blockId == BlockTrailer)
                break;

            if (blockId == BlockExtension)
            {
                ReadExtension(data, ref pos, ref gce);
                continue;
            }

            if (blockId != BlockImageDescriptor)
                throw new InvalidDataException($"Unexpected GIF block: 0x{blockId:X2}.");

            totalBytes += frameBytes;
            if (totalBytes > MaxDecodedBytes)
                throw new InvalidDataException($"GIF decoded size exceeds {MaxDecodedBytes / (1024 * 1024)} MB limit.");

            frames.Add(ReadFrame(data, ref pos, size.X, size.Y, globalColorTable, canvas, previousCanvas, gce));
            gce = GraphicControlState.Default;
        }

        if (frames.Count == 0)
            throw new InvalidDataException("GIF contains no image frames.");

        return new DecodedGif(size.X, size.Y, frames);
    }

    private static byte ReadByte(byte[] data, ref int pos)
    {
        if (pos >= data.Length)
            throw new InvalidDataException("Unexpected end of GIF stream.");

        return data[pos++];
    }

    private static ushort ReadUInt16(byte[] data, ref int pos)
    {
        if (pos + 2 > data.Length)
            throw new InvalidDataException("Unexpected end of GIF stream.");

        var value = (ushort) (data[pos] | (data[pos + 1] << 8));
        pos += 2;
        return value;
    }

    private static Rgba32[] ReadColorTable(byte[] data, ref int pos, int colorCount)
    {
        var byteCount = colorCount * 3;
        if (pos + byteCount > data.Length)
            throw new InvalidDataException("Unexpected end of GIF color table.");

        var table = new Rgba32[colorCount];
        for (var i = 0; i < colorCount; i++)
        {
            table[i] = new Rgba32(data[pos], data[pos + 1], data[pos + 2], 255);
            pos += 3;
        }

        return table;
    }

    private static void ReadExtension(byte[] data, ref int pos, ref GraphicControlState gce)
    {
        var label = ReadByte(data, ref pos);
        if (label != ExtensionGraphicControl)
        {
            SkipSubBlocks(data, ref pos);
            return;
        }

        var blockSize = ReadByte(data, ref pos);
        if (blockSize != 4)
            throw new InvalidDataException($"Invalid Graphic Control Extension size: {blockSize}.");

        var packed = ReadByte(data, ref pos);
        var delayCentiseconds = ReadUInt16(data, ref pos);
        var transparentIndex = ReadByte(data, ref pos);
        if (ReadByte(data, ref pos) != 0)
            throw new InvalidDataException("Missing Graphic Control Extension terminator.");

        gce.DisposalMethod = (packed >> 2) & 0x07;
        gce.HasTransparency = (packed & 0x01) != 0;
        gce.TransparentColorIndex = transparentIndex;
        // Clamp 0-10ms delays to 100ms, matching standard GIF players.
        gce.DelaySeconds = delayCentiseconds < 2 ? 0.1f : delayCentiseconds / 100f;
    }

    private static DecodedGifFrame ReadFrame(
        byte[] data,
        ref int pos,
        int screenWidth,
        int screenHeight,
        Rgba32[]? globalColorTable,
        Rgba32[] canvas,
        Rgba32[] previousCanvas,
        GraphicControlState gce)
    {
        var left = ReadUInt16(data, ref pos);
        var top = ReadUInt16(data, ref pos);
        var frameWidth = ReadUInt16(data, ref pos);
        var frameHeight = ReadUInt16(data, ref pos);
        var packed = ReadByte(data, ref pos);

        var hasLocalColorTable = (packed & 0x80) != 0;
        var interlaced = (packed & 0x40) != 0;
        var localColorTableSize = 1 << ((packed & 0x07) + 1);

        var colorTable = hasLocalColorTable
            ? ReadColorTable(data, ref pos, localColorTableSize)
            : globalColorTable;

        if (colorTable == null)
            throw new InvalidDataException("GIF frame has no color table.");

        var minCodeSize = ReadByte(data, ref pos);
        var compressed = ReadSubBlocks(data, ref pos);
        var framePixelCount = (long) frameWidth * frameHeight;
        if (framePixelCount * 4 > MaxDecodedBytes)
            throw new InvalidDataException($"GIF frame decoded size exceeds {MaxDecodedBytes / (1024 * 1024)} MB limit.");

        var indices = DecodeLzw(compressed, minCodeSize, (int) framePixelCount, out var decodedCount);

        if (gce.DisposalMethod == 3)
            Array.Copy(canvas, previousCanvas, canvas.Length);

        CompositeFrame(canvas, screenWidth, screenHeight, left, top, frameWidth, frameHeight, interlaced, indices, decodedCount, colorTable, gce);

        var pixels = new Rgba32[canvas.Length];
        Array.Copy(canvas, pixels, canvas.Length);

        ApplyDisposal(canvas, previousCanvas, screenWidth, screenHeight, left, top, frameWidth, frameHeight, gce.DisposalMethod);

        return new DecodedGifFrame(pixels, gce.DelaySeconds);
    }

    private static void CompositeFrame(
        Rgba32[] canvas,
        int screenWidth,
        int screenHeight,
        int left,
        int top,
        int frameWidth,
        int frameHeight,
        bool interlaced,
        byte[] indices,
        int decodedCount,
        Rgba32[] colorTable,
        GraphicControlState gce)
    {
        var pixelIndex = 0;

        if (!interlaced)
        {
            for (var y = 0; y < frameHeight; y++)
            {
                DrawRow(canvas, screenWidth, screenHeight, left, top + y, frameWidth, indices, decodedCount, ref pixelIndex, colorTable, gce);
            }

            return;
        }

        for (var pass = 0; pass < InterlaceStartRow.Length; pass++)
        {
            for (var y = InterlaceStartRow[pass]; y < frameHeight; y += InterlaceRowStep[pass])
            {
                DrawRow(canvas, screenWidth, screenHeight, left, top + y, frameWidth, indices, decodedCount, ref pixelIndex, colorTable, gce);
            }
        }
    }

    private static void DrawRow(
        Rgba32[] canvas,
        int screenWidth,
        int screenHeight,
        int left,
        int canvasY,
        int frameWidth,
        byte[] indices,
        int decodedCount,
        ref int pixelIndex,
        Rgba32[] colorTable,
        GraphicControlState gce)
    {
        for (var x = 0; x < frameWidth; x++)
        {
            if (pixelIndex >= decodedCount)
                return;

            var colorIndex = indices[pixelIndex++];
            if (gce.HasTransparency && colorIndex == gce.TransparentColorIndex)
                continue;

            var canvasX = left + x;
            if ((uint) canvasX >= (uint) screenWidth || (uint) canvasY >= (uint) screenHeight)
                continue;

            if (colorIndex < colorTable.Length)
                canvas[canvasY * screenWidth + canvasX] = colorTable[colorIndex];
        }
    }

    private static void ApplyDisposal(
        Rgba32[] canvas,
        Rgba32[] previousCanvas,
        int screenWidth,
        int screenHeight,
        int left,
        int top,
        int frameWidth,
        int frameHeight,
        int disposalMethod)
    {
        if (disposalMethod == 2)
        {
            var maxX = Math.Min(screenWidth, left + frameWidth);
            var maxY = Math.Min(screenHeight, top + frameHeight);
            for (var y = Math.Max(0, top); y < maxY; y++)
            {
                var rowOffset = y * screenWidth;
                for (var x = Math.Max(0, left); x < maxX; x++)
                {
                    canvas[rowOffset + x] = default;
                }
            }
        }
        else if (disposalMethod == 3)
        {
            Array.Copy(previousCanvas, canvas, canvas.Length);
        }
    }

    private static byte[] ReadSubBlocks(byte[] data, ref int pos)
    {
        var scanPos = pos;
        var totalSize = 0;

        while (true)
        {
            var size = ReadByte(data, ref scanPos);
            if (size == 0)
                break;

            if (scanPos + size > data.Length)
                throw new InvalidDataException("Unexpected end of GIF sub-block.");

            totalSize += size;
            scanPos += size;
        }

        var result = new byte[totalSize];
        var writePos = 0;

        while (true)
        {
            var size = data[pos++];
            if (size == 0)
                break;

            Array.Copy(data, pos, result, writePos, size);
            pos += size;
            writePos += size;
        }

        return result;
    }

    private static void SkipSubBlocks(byte[] data, ref int pos)
    {
        while (true)
        {
            var size = ReadByte(data, ref pos);
            if (size == 0)
                break;

            if (pos + size > data.Length)
                throw new InvalidDataException("Unexpected end of GIF sub-block.");

            pos += size;
        }
    }

    private static byte[] DecodeLzw(byte[] data, int minCodeSize, int pixelCount, out int decodedCount)
    {
        if (minCodeSize is < 2 or > 8)
            throw new InvalidDataException($"Invalid GIF LZW minimum code size: {minCodeSize}.");

        var clearCode = 1 << minCodeSize;
        var endOfInfoCode = clearCode + 1;
        var codeSize = minCodeSize + 1;
        var nextCode = endOfInfoCode + 1;
        var codeMask = (1 << codeSize) - 1;

        var prefix = new int[MaxLzwTableSize];
        var suffix = new byte[MaxLzwTableSize];
        var stack = new byte[MaxLzwTableSize];

        for (var i = 0; i < clearCode; i++)
        {
            prefix[i] = -1;
            suffix[i] = (byte) i;
        }

        var output = new byte[pixelCount];
        var outputIndex = 0;
        var bitBuffer = 0;
        var bitCount = 0;
        var dataIndex = 0;
        var oldCode = -1;
        byte firstChar = 0;

        while (outputIndex < pixelCount)
        {
            while (bitCount < codeSize && dataIndex < data.Length)
            {
                bitBuffer |= data[dataIndex++] << bitCount;
                bitCount += 8;
            }

            if (bitCount < codeSize)
                break;

            var code = bitBuffer & codeMask;
            bitBuffer >>= codeSize;
            bitCount -= codeSize;

            if (code == clearCode)
            {
                codeSize = minCodeSize + 1;
                nextCode = endOfInfoCode + 1;
                codeMask = (1 << codeSize) - 1;
                oldCode = -1;
                continue;
            }

            if (code == endOfInfoCode)
                break;

            if (oldCode == -1)
            {
                if (code >= clearCode)
                    throw new InvalidDataException("Invalid initial LZW code.");

                output[outputIndex++] = suffix[code];
                oldCode = code;
                firstChar = suffix[code];
                continue;
            }

            var inCode = code;
            var stackTop = 0;

            if (code >= nextCode)
            {
                if (code > nextCode)
                    throw new InvalidDataException("Corrupt LZW stream.");

                stack[stackTop++] = firstChar;
                code = oldCode;
            }

            while (code >= clearCode)
            {
                stack[stackTop++] = suffix[code];
                code = prefix[code];
                if (stackTop >= MaxLzwTableSize)
                    throw new InvalidDataException("LZW stack overflow.");
            }

            firstChar = suffix[code];
            stack[stackTop++] = firstChar;

            while (stackTop > 0 && outputIndex < pixelCount)
            {
                output[outputIndex++] = stack[--stackTop];
            }

            if (nextCode < MaxLzwTableSize)
            {
                prefix[nextCode] = oldCode;
                suffix[nextCode] = firstChar;
                nextCode++;

                if (nextCode > codeMask && codeSize < 12)
                {
                    codeSize++;
                    codeMask = (1 << codeSize) - 1;
                }
            }

            oldCode = inCode;
        }

        decodedCount = outputIndex;
        return output;
    }
}
