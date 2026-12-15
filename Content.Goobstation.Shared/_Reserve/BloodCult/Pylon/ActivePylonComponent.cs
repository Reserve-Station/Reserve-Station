// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Pylon;

/// <summary>
/// Component added to active pylons.
/// Can be interacted with by cultists to toggle it.
/// </summary>
[RegisterComponent, NetworkedComponent, Access(typeof(PylonSystem))]
[AutoGenerateComponentPause, AutoGenerateComponentState]
public sealed partial class ActivePylonComponent : Component
{
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField, AutoNetworkedField]
    public TimeSpan NextCorrupt;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField, AutoNetworkedField]
    public TimeSpan NextHeal;
}
