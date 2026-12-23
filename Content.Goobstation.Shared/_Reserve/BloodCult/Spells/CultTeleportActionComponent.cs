// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Robust.Shared.Audio;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Spells;

[RegisterComponent, NetworkedComponent]
public sealed partial class CultTeleportActionComponent : Component
{
    [DataField]
    public SoundSpecifier? TeleportInSound;

    [DataField]
    public SoundSpecifier? TeleportOutSound;

    [DataField]
    public EntityUid Target;
}
