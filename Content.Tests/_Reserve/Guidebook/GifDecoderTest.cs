// SPDX-FileCopyrightText: 2026 echonyte/echotry
// SPDX-FileCopyrightText: 2026 Reserve Station
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.IO;
using System.Text;
using Content.Client._Reserve.Guidebook;
using NUnit.Framework;
using SixLabors.ImageSharp.PixelFormats;

namespace Content.Tests._Reserve.Guidebook;

[TestFixture]
[TestOf(typeof(GifDecoder))]
public sealed class GifDecoderTest
{
    [Test]
    public void DecodeSingleFrameGif()
    {
        // 1x1 red GIF89a
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true))
        {
            bw.Write(Encoding.ASCII.GetBytes("GIF89a"));
            bw.Write((ushort) 1);
            bw.Write((ushort) 1);
            bw.Write((byte) 0x80);
            bw.Write((byte) 0);
            bw.Write((byte) 0);

            // Palette: [0] = Red, [1] = Black
            bw.Write((byte) 255);
            bw.Write((byte) 0);
            bw.Write((byte) 0);
            bw.Write((byte) 0);
            bw.Write((byte) 0);
            bw.Write((byte) 0);

            bw.Write((byte) 0x2C);
            bw.Write((ushort) 0);
            bw.Write((ushort) 0);
            bw.Write((ushort) 1);
            bw.Write((ushort) 1);
            bw.Write((byte) 0);

            // LZW: minCodeSize=2, codes 4, 0, 5
            bw.Write((byte) 2);
            bw.Write((byte) 2);
            bw.Write((byte) 0x44);
            bw.Write((byte) 0x01);
            bw.Write((byte) 0);
            bw.Write((byte) 0x3B);
        }

        var bytes = ms.ToArray();
        var size = GifDecoder.ReadSize(bytes);
        var gif = GifDecoder.Decode(bytes);

        Assert.That(size.X, Is.EqualTo(1));
        Assert.That(size.Y, Is.EqualTo(1));
        Assert.That(gif.Width, Is.EqualTo(1));
        Assert.That(gif.Height, Is.EqualTo(1));
        Assert.That(gif.Frames, Has.Count.EqualTo(1));
        Assert.That(gif.Frames[0].Pixels[0], Is.EqualTo(new Rgba32(255, 0, 0, 255)));
    }

    [Test]
    public void DecodeAnimatedGifWithDisposalAndTransparency()
    {
        // 1x1 2-frame GIF89a: frame 1 red (disposal=2, 250ms), frame 2 transparent (500ms)
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true))
        {
            bw.Write(Encoding.ASCII.GetBytes("GIF89a"));
            bw.Write((ushort) 1);
            bw.Write((ushort) 1);
            bw.Write((byte) 0x80);
            bw.Write((byte) 0);
            bw.Write((byte) 0);

            bw.Write((byte) 255);
            bw.Write((byte) 0);
            bw.Write((byte) 0);
            bw.Write((byte) 0);
            bw.Write((byte) 255);
            bw.Write((byte) 0);

            bw.Write((byte) 0x21);
            bw.Write((byte) 0xF9);
            bw.Write((byte) 4);
            bw.Write((byte) 0x08);
            bw.Write((ushort) 25);
            bw.Write((byte) 0);
            bw.Write((byte) 0);

            bw.Write((byte) 0x2C);
            bw.Write((ushort) 0);
            bw.Write((ushort) 0);
            bw.Write((ushort) 1);
            bw.Write((ushort) 1);
            bw.Write((byte) 0);
            bw.Write((byte) 2);
            bw.Write((byte) 2);
            bw.Write((byte) 0x44);
            bw.Write((byte) 0x01);
            bw.Write((byte) 0);

            bw.Write((byte) 0x21);
            bw.Write((byte) 0xF9);
            bw.Write((byte) 4);
            bw.Write((byte) 0x01);
            bw.Write((ushort) 50);
            bw.Write((byte) 1);
            bw.Write((byte) 0);

            bw.Write((byte) 0x2C);
            bw.Write((ushort) 0);
            bw.Write((ushort) 0);
            bw.Write((ushort) 1);
            bw.Write((ushort) 1);
            bw.Write((byte) 0);
            bw.Write((byte) 2);
            bw.Write((byte) 2);
            bw.Write((byte) 0x4C);
            bw.Write((byte) 0x01);
            bw.Write((byte) 0);

            bw.Write((byte) 0x3B);
        }

        var gif = GifDecoder.Decode(ms.ToArray());

        Assert.That(gif.Frames, Has.Count.EqualTo(2));
        Assert.That(gif.Frames[0].DelaySeconds, Is.EqualTo(0.25f).Within(0.001f));
        Assert.That(gif.Frames[0].Pixels[0], Is.EqualTo(new Rgba32(255, 0, 0, 255)));

        Assert.That(gif.Frames[1].DelaySeconds, Is.EqualTo(0.50f).Within(0.001f));
        Assert.That(gif.Frames[1].Pixels[0], Is.EqualTo(new Rgba32(0, 0, 0, 0)));
    }

    [Test]
    public void DecodeTruncatedFramePreservesPreviousPixels()
    {
        // 2x1 GIF89a: frame 1 is blue, blue; frame 2 has data for only the first pixel (green)
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true))
        {
            bw.Write(Encoding.ASCII.GetBytes("GIF89a"));
            bw.Write((ushort) 2);
            bw.Write((ushort) 1);
            bw.Write((byte) 0x81);
            bw.Write((byte) 0);
            bw.Write((byte) 0);

            // Palette: red, green, blue, black
            bw.Write(new byte[] { 255, 0, 0, 0, 255, 0, 0, 0, 255, 0, 0, 0 });

            // Frame 1: codes 4, 2, 2, 5
            bw.Write((byte) 0x2C);
            bw.Write((ushort) 0);
            bw.Write((ushort) 0);
            bw.Write((ushort) 2);
            bw.Write((ushort) 1);
            bw.Write((byte) 0);
            bw.Write((byte) 2);
            bw.Write((byte) 2);
            bw.Write((byte) 0x94);
            bw.Write((byte) 0x0A);
            bw.Write((byte) 0);

            // Frame 2: codes 4, 1, 5 (one pixel instead of two)
            bw.Write((byte) 0x2C);
            bw.Write((ushort) 0);
            bw.Write((ushort) 0);
            bw.Write((ushort) 2);
            bw.Write((ushort) 1);
            bw.Write((byte) 0);
            bw.Write((byte) 2);
            bw.Write((byte) 2);
            bw.Write((byte) 0x4C);
            bw.Write((byte) 0x01);
            bw.Write((byte) 0);

            bw.Write((byte) 0x3B);
        }

        var gif = GifDecoder.Decode(ms.ToArray());

        Assert.That(gif.Frames, Has.Count.EqualTo(2));
        Assert.That(gif.Frames[0].Pixels[1], Is.EqualTo(new Rgba32(0, 0, 255, 255)));
        Assert.That(gif.Frames[1].Pixels[0], Is.EqualTo(new Rgba32(0, 255, 0, 255)));
        Assert.That(gif.Frames[1].Pixels[1], Is.EqualTo(new Rgba32(0, 0, 255, 255)));
    }

    [Test]
    public void DecodeInvalidHeaderThrows()
    {
        var bytes = Encoding.ASCII.GetBytes("PNG1234567");
        Assert.Throws<InvalidDataException>(() => GifDecoder.Decode(bytes));
    }

    [Test]
    public void DecodeHugeDimensionsThrowsInvalidData()
    {
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true))
        {
            bw.Write(Encoding.ASCII.GetBytes("GIF89a"));
            bw.Write(ushort.MaxValue);
            bw.Write(ushort.MaxValue);
            bw.Write((byte) 0x00);
            bw.Write((byte) 0);
            bw.Write((byte) 0);
        }

        var bytes = ms.ToArray();
        Assert.Throws<InvalidDataException>(() => GifDecoder.ReadSize(bytes));
        Assert.Throws<InvalidDataException>(() => GifDecoder.Decode(bytes));
    }

    [Test]
    public void DecodeInvalidMinCodeSizeThrowsInvalidData()
    {
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true))
        {
            bw.Write(Encoding.ASCII.GetBytes("GIF89a"));
            bw.Write((ushort) 1);
            bw.Write((ushort) 1);
            bw.Write((byte) 0x80);
            bw.Write((byte) 0);
            bw.Write((byte) 0);

            bw.Write((byte) 255);
            bw.Write((byte) 0);
            bw.Write((byte) 0);
            bw.Write((byte) 0);
            bw.Write((byte) 0);
            bw.Write((byte) 0);

            bw.Write((byte) 0x2C);
            bw.Write((ushort) 0);
            bw.Write((ushort) 0);
            bw.Write((ushort) 1);
            bw.Write((ushort) 1);
            bw.Write((byte) 0);

            bw.Write((byte) 9);
            bw.Write((byte) 0);
            bw.Write((byte) 0x3B);
        }

        var bytes = ms.ToArray();
        Assert.Throws<InvalidDataException>(() => GifDecoder.Decode(bytes));
    }
}
