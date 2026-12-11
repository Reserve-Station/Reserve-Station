// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Goobstation.Heretic.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentPause] // Reserve: Trauma heretic
public sealed partial class RustbringerComponent : Component
{
    [DataField]
    public DamageModifierSet ModifierSet = new()
    {
        Coefficients =
        {
            { "Caustic", 0f },
            { "Poison", 0f },
            { "Radiation", 0f },
            { "Cellular", 0f },
        },
    };

    [DataField]
    // Reserve start: Trauma heretic
    public EntProtoId Effect = "TileHereticRustRune";

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan NextUpdate = TimeSpan.Zero;
    // Reserve end

    [DataField]
    public TimeSpan Delay = TimeSpan.FromMilliseconds(200); // Reserve: Trauma heretic
}
