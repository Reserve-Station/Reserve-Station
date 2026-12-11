// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Robust.Shared.GameStates;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;
using Robust.Shared.Utility;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Goobstation.Heretic.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true), AutoGenerateComponentPause]
public sealed partial class VoidCurseComponent : BaseSpriteOverlayComponent
{
    [DataField]
    public float Lifetime = 5f; // 6s on 1 stack, 12s on max stack // Reserve: Trauma heretic

    [DataField]
    public float MaxLifetime = 5f;

    [DataField]
    public float LifetimeIncreasePerLevel = 1f; // Reserve: Trauma heretic

    [DataField, AutoNetworkedField]
    public float Stacks;

    [DataField]
    public float MinStacksToMute = 4f; // Reserve: Trauma heretic

    [DataField]
    // Reserve start: Trauma heretic
    public float MaxStacks = 7f;

    [DataField]
    public TimeSpan Timer = TimeSpan.FromSeconds(1);
    // Reserve end

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan NextUpdate = TimeSpan.Zero;

    [DataField]
    public string OverlayStateNormal = "void_chill_partial";

    [DataField]
    public string OverlayStateMax = "void_chill_oh_fuck";

    public override Enum Key { get; set; } = VoidCurseKey.Key;

    [DataField]
    public override SpriteSpecifier? Sprite { get; set; } =
        new SpriteSpecifier.Rsi(new ResPath("_Goobstation/Heretic/void_overlay.rsi"), "void_chill_partial");
}

public enum VoidCurseKey : byte
{
    Key,
}
