// SPDX-FileCopyrightText: 2026 Space Station 14 Contributors
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Heretic;

using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Utility;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared.Heretic;

// Reserve start: Trauma heretic
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState(true), AutoGenerateComponentPause]
// Reserve end
public sealed partial class HereticCombatMarkComponent : BaseSpriteOverlayComponent
{
    [DataField, AutoNetworkedField]
    public HereticPath Path = HereticPath.Blade; // Reserve: Trauma heretic

    [DataField]
    public TimeSpan MaxDisappearTime = TimeSpan.FromSeconds(15); // Reserve: Trauma heretic

    [DataField]
    public TimeSpan DisappearTime = TimeSpan.FromSeconds(15); // Reserve: Trauma heretic

    [DataField]
    public int Repetitions = 1;

    // Reserve start: Trauma heretic
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan NextDisappear;
    // Reserve end

    [DataField]
    public SoundSpecifier? TriggerSound = new SoundPathSpecifier("/Audio/_Goobstation/Heretic/repulse.ogg");

    [DataField]
    public override SpriteSpecifier? Sprite { get; set; } =
        new SpriteSpecifier.Rsi(new("_Goobstation/Heretic/combat_marks.rsi"), "blade");

    public override Enum Key { get; set; } = HereticCombatMarkKey.Key;
}

public enum HereticCombatMarkKey : byte
{
    Key,
}
