// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using System.Numerics;
using Content.Shared.Tag;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared._Goobstation.Heretic.Components;

// Reserve start: Trauma heretic
[RegisterComponent, NetworkedComponent]
public sealed partial class RustRuneComponent : BaseSpriteOverlayComponent
// Reserve end
{
    /* Reserve: removed
    /// <summary>
    /// If there is no rusted wall sprite - add rust overlay.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool RustOverlay;

    */
    [DataField]
    public ProtoId<TagPrototype> DiagonalTag = "Diagonal";
    /* Reserve: removed

    [DataField, AutoNetworkedField]
    public Vector2 RuneOffset = Vector2.Zero;
    */

    [DataField]
    public Vector2 DiagonalOffset = new(0.25f, -0.25f);

    [DataField]
    public string? SelectedRune; // Reserve: Trauma heretic

    [DataField]
    public Vector2? SelectedOffset; // Reserve: Trauma heretic

    [DataField]
    public List<string> RuneStates = new() // Reserve: Trauma heretic
    {
        // Reserve start: Trauma heretic
        "small_rune_1",
        "small_rune_2",
        "small_rune_3",
        "small_rune_4",
        "small_rune_5",
        "small_rune_6",
        "small_rune_7",
        "small_rune_8",
        "small_rune_9",
        "small_rune_10",
        "small_rune_11",
        "small_rune_12",
        // Reserve end
    };

    public override Enum Key { get; set; } = RustRuneKey.Key; // Reserve: Trauma heretic

    [DataField]
    // Reserve start: Trauma heretic
    public override SpriteSpecifier? Sprite { get; set; } =
        new SpriteSpecifier.Rsi(new ResPath("_Goobstation/Heretic/Effects/effects.rsi"), "small_rune_1");
    // Reserve end
}

public enum RustRuneKey : byte
{
    Key // Reserve: Trauma heretic
}
