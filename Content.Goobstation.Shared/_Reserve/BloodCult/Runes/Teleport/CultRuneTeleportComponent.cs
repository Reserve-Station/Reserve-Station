// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Robust.Shared.Audio;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Runes.Teleport;

[RegisterComponent, NetworkedComponent]
public sealed partial class CultRuneTeleportComponent : Component
{
    [DataField]
    public float TeleportGatherRange = 0.65f;

    [DataField]
    public string Name = string.Empty;

    [DataField]
    public SoundPathSpecifier TeleportInSound = new("/Audio/_EinsteinEngines/Shadowling/veilin.ogg");

    [DataField]
    public SoundPathSpecifier TeleportOutSound = new("/Audio/_EinsteinEngines/Shadowling/veilout.ogg");
}
