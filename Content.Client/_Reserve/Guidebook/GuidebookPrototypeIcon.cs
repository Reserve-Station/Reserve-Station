// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Graphics.RSI;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Client._Reserve.Guidebook;

/// <param name="Size">Size in virtual pixels, with layer and sprite scale applied.</param>
/// <param name="Offset">Layer offset in virtual pixels, Y pointing down.</param>
public readonly record struct GuidebookIconLayer(Texture Texture, Color Color, Vector2 Size, Vector2 Offset);

/// <summary>
/// Caches the first frame of every visible sprite layer of an entity prototype,
/// so guidebook cards can show it without keeping a spawned entity per icon.
/// </summary>
public sealed class GuidebookIconSystem : EntitySystem
{
    [Dependency] private readonly IPrototypeManager _prototype = default!;
    [Dependency] private readonly AppearanceSystem _appearance = default!;

    private readonly Dictionary<EntProtoId, List<GuidebookIconLayer>> _cache = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PrototypesReloadedEventArgs>(_ => _cache.Clear());
    }

    public IReadOnlyList<GuidebookIconLayer> GetLayers(EntProtoId id)
    {
        if (_cache.TryGetValue(id, out var cached))
            return cached;

        var layers = new List<GuidebookIconLayer>();
        _cache[id] = layers;

        if (!_prototype.HasIndex(id))
            return layers;

        var dummy = Spawn(id, MapCoordinates.Nullspace);
        if (TryComp<SpriteComponent>(dummy, out var sprite))
        {
            _appearance.OnChangeData(dummy, sprite);

            foreach (var layer in sprite.AllLayers)
            {
                if (!layer.Visible)
                    continue;

                var texture = layer.Texture;
                if (texture == null && layer.RsiState.IsValid)
                {
                    var rsi = layer.Rsi ?? sprite.BaseRSI;
                    if (rsi != null && rsi.TryGetState(layer.RsiState, out var state))
                        texture = state.GetFrame(RsiDirection.South, 0);
                }

                if (texture == null)
                    continue;

                // Like SpriteView, keep layer offsets but not the sprite's own offset, which centering removes anyway.
                var offset = layer is SpriteComponent.Layer spriteLayer ? spriteLayer.Offset : Vector2.Zero;
                layers.Add(new GuidebookIconLayer(
                    texture,
                    layer.Color * sprite.Color,
                    Vector2.Abs((Vector2) texture.Size * layer.Scale * sprite.Scale),
                    offset * sprite.Scale * EyeManager.PixelsPerMeter * new Vector2(1, -1)));
            }
        }

        Del(dummy);
        return layers;
    }
}

/// <summary>
/// Static picture of an entity prototype with all of its sprite layers.
/// </summary>
public sealed class GuidebookPrototypeIcon : Control
{
    private readonly IReadOnlyList<GuidebookIconLayer> _layers;
    private readonly Vector2 _size;
    private readonly Vector2 _center;

    public GuidebookPrototypeIcon(EntProtoId id)
    {
        _layers = IoCManager.Resolve<IEntityManager>().System<GuidebookIconSystem>().GetLayers(id);
        Margin = new Thickness(5);

        if (_layers.Count == 0)
            return;

        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);
        foreach (var layer in _layers)
        {
            min = Vector2.Min(min, layer.Offset - layer.Size / 2);
            max = Vector2.Max(max, layer.Offset + layer.Size / 2);
        }

        _size = max - min;
        _center = (min + max) / 2;
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        return _size;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        foreach (var layer in _layers)
        {
            var topLeft = (Vector2) PixelSize / 2 + (layer.Offset - _center - layer.Size / 2) * UIScale;
            handle.DrawTextureRect(layer.Texture, UIBox2.FromDimensions(topLeft, layer.Size * UIScale), layer.Color);
        }
    }
}
