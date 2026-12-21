// SPDX-FileCopyrightText: 2026 echonyte/echotry
// SPDX-FileCopyrightText: 2026 Reserve Station
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Shared.ContentPack;
using Robust.Shared.IoC;
using Robust.Shared.Log;
using Robust.Shared.Maths;
using Robust.Shared.Utility;
using SixLabors.ImageSharp.PixelFormats;

namespace Content.Client._Reserve.Guidebook;

public sealed class GuideGifResource : BaseResource
{
    private IResourceManager _resManager = default!;
    private IClyde _clyde = default!;
    private ISawmill _sawmill = default!;
    private ResPath _path;
    private OwnedTexture? _texture;
    private Task<(DecodedGif? Gif, Exception? Error)>? _decodeTask;
    private CancellationTokenSource? _decodeCts;
    private IReadOnlyList<DecodedGifFrame>? _frames;

    private int _uploadedFrame = -1;
    private int _currentFrame;
    private float _frameTimer;
    private uint? _lastAdvanceFrame;
    private int _refCount;
    private bool _failed;
    private bool _disposed;

    public Vector2i Size { get; private set; }
    public int FrameCount => _frames?.Count ?? 0;
    public int CurrentFrame => _currentFrame;

    public override void Load(IDependencyCollection dependencies, ResPath path)
    {
        _resManager = dependencies.Resolve<IResourceManager>();
        _clyde = dependencies.Resolve<IClyde>();
        _sawmill = dependencies.Resolve<ILogManager>().GetSawmill("guide.gif");
        _path = path;

        var header = new byte[10];
        using (var stream = _resManager.ContentFileRead(path))
        {
            var offset = 0;
            while (offset < header.Length)
            {
                var read = stream.Read(header, offset, header.Length - offset);
                if (read == 0)
                    throw new InvalidDataException($"Stream is too short to be a valid GIF: '{path}'.");

                offset += read;
            }
        }

        Size = GifDecoder.ReadSize(header);
    }

    public bool TryGetTexture([NotNullWhen(true)] out Texture? texture)
    {
        texture = null;
        if (!EnsureFramesReady() || _texture == null)
            return false;

        texture = _texture;
        return true;
    }

    public void AdvanceFrame(uint curFrame, float deltaSeconds)
    {
        if (!EnsureFramesReady() || _frames is not { Count: > 1 })
            return;

        if (_lastAdvanceFrame == curFrame)
            return;

        _lastAdvanceFrame = curFrame;
        _frameTimer += Math.Clamp(deltaSeconds, 0f, 0.5f);

        var previousFrame = _currentFrame;
        while (_frameTimer >= _frames[_currentFrame].DelaySeconds)
        {
            _frameTimer -= _frames[_currentFrame].DelaySeconds;
            _currentFrame = (_currentFrame + 1) % _frames.Count;
        }

        if (_currentFrame != previousFrame)
            UploadFrame(_currentFrame);
    }

    public void Retain()
    {
        if (_disposed)
            return;

        _refCount++;
        if (!_failed && _frames == null && _decodeTask == null)
            StartDecode();
    }

    public void Release()
    {
        if (_refCount == 0 || --_refCount > 0)
            return;

        _frames = null;
        CancelDecode();
        _texture?.Dispose();
        _texture = null;
        _uploadedFrame = -1;
        _currentFrame = 0;
        _frameTimer = 0f;
        _lastAdvanceFrame = null;
    }

    private void StartDecode()
    {
        byte[] bytes;
        try
        {
            bytes = ReadFileBytes(_resManager, _path);
        }
        catch (Exception e)
        {
            _sawmill.Error($"Failed to read GIF '{_path}': {e.Message}");
            _failed = true;
            return;
        }

        _decodeCts = new CancellationTokenSource();
        var token = _decodeCts.Token;
        _decodeTask = Task.Run(() => DecodeSafe(bytes, token), token);
    }

    private static (DecodedGif? Gif, Exception? Error) DecodeSafe(byte[] bytes, CancellationToken token)
    {
        try
        {
            return (GifDecoder.Decode(bytes, token), null);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception e)
        {
            return (null, e);
        }
    }

    private void CancelDecode()
    {
        _decodeCts?.Cancel();
        _decodeCts?.Dispose();
        _decodeCts = null;
        _decodeTask = null;
    }

    private bool EnsureFramesReady()
    {
        if (_disposed || _failed)
            return false;

        if (_frames != null)
            return true;

        if (_refCount == 0 || _decodeTask is not { IsCompleted: true } task)
            return false;

        _decodeTask = null;
        _decodeCts?.Dispose();
        _decodeCts = null;

        if (task.IsCanceled)
            return false;

#pragma warning disable RA0004 // Task is already completed above.
        var (gif, error) = task.Result;
#pragma warning restore RA0004

        if (error != null || gif == null)
        {
            _sawmill.Error($"Failed to decode GIF '{_path}': {error?.Message ?? "Unknown error."}");
            _failed = true;
            return false;
        }

        _frames = gif.Value.Frames;
        _texture ??= _clyde.CreateBlankTexture<Rgba32>(Size, _path.ToString());

        UploadFrame(0);
        return true;
    }

    private void UploadFrame(int index)
    {
        if (_texture == null || _frames == null || _uploadedFrame == index)
            return;

        _texture.SetSubImage(Vector2i.Zero, Size, _frames[index].Pixels);
        _uploadedFrame = index;
    }

    private static byte[] ReadFileBytes(IResourceManager resManager, ResPath path)
    {
        using var stream = resManager.ContentFileRead(path);
        using var ms = stream.CanSeek ? new MemoryStream((int) stream.Length) : new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }

    public override void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _texture?.Dispose();
        _texture = null;
        _frames = null;
        CancelDecode();
    }
}
