// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
namespace Content.Goobstation.Shared._Reserve.BloodCult.Constructs.SoulShard;

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class SoulShardComponent : Component
{
    [DataField, AutoNetworkedField]
    public bool IsBlessed;

    [DataField]
    public Color BlessedLightColor = Color.LightCyan;

    /// <summary>
    /// Cult rule assigned on shard creation
    /// If blessed this is null
    /// </summary>
    [DataField]
    public EntityUid? CultRule;
}
