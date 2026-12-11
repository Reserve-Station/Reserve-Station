using System.Numerics;
using Robust.Shared.Utility;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Shitcode.Heretic.SpriteOverlay;

public abstract partial class BaseSpriteOverlayComponent : Component
{
    public abstract Enum Key { get; set; }

    public abstract SpriteSpecifier? Sprite { get; set; }

    public virtual bool Unshaded { get; set; } = true;

    public virtual Vector2 Offset { get; set; } = Vector2.Zero;
    // Reserve start: Trauma heretic

    public virtual Color Color { get; set; } = Color.White;

    public virtual bool Active { get; set; } = true;
    // Reserve end
}
