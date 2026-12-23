// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.EntityEffects;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Spells;

/// <summary>
/// Mark applied to victims that were hit by stun spell
/// Triggered by hitting with any cult weapon, deals stamina damage on trigger
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentPause]
public sealed partial class BloodCultCombatMarkComponent : BaseSpriteOverlayComponent
{
    [DataField]
    public TimeSpan Duration = TimeSpan.FromSeconds(15);

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan DisappearTime;

    // A wide swing or two hits in one tick must not consume the same mark twice.
    public bool Consumed;

    [DataField]
    public ProtoId<EntityEffectPrototype> Effect = "CultCombatMarkTriggerEffect";

    [DataField]
    public override SpriteSpecifier? Sprite { get; set; } =
        new SpriteSpecifier.Rsi(new("_Reserve/BloodCult/Effects/mark.rsi"), "cult-mark");

    public override Enum Key { get; set; } = BloodCultCombatMarkKey.Key;
}

public enum BloodCultCombatMarkKey : byte
{
    Key,
}
