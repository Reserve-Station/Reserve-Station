using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Tag;

namespace Content.Shared._Reserve.Heretic.Components.PathSpecific.Rust;

[RegisterComponent, NetworkedComponent]
public sealed partial class RustOverlayComponent : BaseSpriteOverlayComponent
{
    [DataField]
    public ProtoId<TagPrototype> DiagonalTag = "Diagonal";

    [DataField]
    public string DiagonalState = "rust_diagonal";

    [DataField]
    public string OverlayState = "rust_default";

    public override Enum Key { get; set; } = RustOverlayKey.Key;

    [DataField]
    public override SpriteSpecifier? Sprite { get; set; } =
        new SpriteSpecifier.Rsi(new ResPath("_Goobstation/Heretic/Effects/effects.rsi"), "rust_default");
}

public enum RustOverlayKey : byte
{
    Key
}
