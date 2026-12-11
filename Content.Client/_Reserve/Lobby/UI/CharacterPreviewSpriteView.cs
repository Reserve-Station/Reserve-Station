using System.Numerics;
using Content.Shared.Humanoid;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._Reserve.Lobby.UI;

/// <summary>
/// A <see cref="SpriteView"/> for character previews that normalizes humanoid sizing to a 1m base frame
/// so wide markings (e.g. 64x32 tails) do not shrink the character, and scales desired height proportionally
/// when constrained so no empty vertical gap appears.
/// </summary>
public sealed class CharacterPreviewSpriteView : SpriteView
{
    private TransformSystem? _transform;

    public CharacterPreviewSpriteView()
    {
        RectClipContent = false;
    }

    private bool IsHumanoidPreview()
    {
        return Entity is var (uid, _, _)
               && !EntMan.Deleted(uid)
               && EntMan.HasComponent<HumanoidAppearanceComponent>(uid);
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        var spriteBounds = base.MeasureOverride(availableSize);
        if (spriteBounds.X <= 0f || spriteBounds.Y <= 0f)
            return spriteBounds;

        var baseSize = IsHumanoidPreview()
            ? Scale * EyeManager.PixelsPerMeter
            : spriteBounds;

        if (Stretch != StretchMode.Fit)
            return baseSize;

        var availX = float.IsInfinity(availableSize.X) ? baseSize.X : MathF.Max(0f, availableSize.X);
        var availY = float.IsInfinity(availableSize.Y) ? baseSize.Y : MathF.Max(0f, availableSize.Y);
        var fitScale = MathF.Min(1f, MathF.Min(availX / baseSize.X, availY / baseSize.Y));

        var height = baseSize.Y * fitScale;
        var width = MathF.Min(availX, MathF.Max(baseSize.X * fitScale, spriteBounds.X * fitScale));

        return new Vector2(width, height);
    }

    protected override void Draw(IRenderHandle renderHandle)
    {
        if (!IsHumanoidPreview())
        {
            base.Draw(renderHandle);
            return;
        }

        if (Entity is not var (uid, sprite, xform))
            return;

        SpriteSystem ??= EntMan.System<SpriteSystem>();
        _transform ??= EntMan.System<TransformSystem>();

        SpriteSystem.ForceUpdate(uid);

        var baseSize = Scale * EyeManager.PixelsPerMeter;
        var stretchVec = Stretch switch
        {
            StretchMode.Fit => Vector2.Min(Size / baseSize, Vector2.One),
            StretchMode.Fill => Size / baseSize,
            _ => Vector2.One,
        };
        var stretch = MathF.Min(stretchVec.X, stretchVec.Y);

        var offset = SpriteOffset
            ? Vector2.Zero
            : -(-EyeRotation).RotateVec(sprite.Offset * Scale) * new Vector2(1, -1) * EyeManager.PixelsPerMeter;

        var position = PixelSize / 2 + offset * stretch * UIScale;
        var scale = Scale * UIScale * stretch;

        var world = renderHandle.DrawingHandleWorld;
        var oldModulate = world.Modulate;
        world.Modulate *= Modulate * ActualModulateSelf;

        renderHandle.DrawEntity(uid, position, scale, WorldRotation, EyeRotation, OverrideDirection, sprite, xform, _transform);
        world.Modulate = oldModulate;
    }
}
