// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Roles.Components;

namespace Content.Goobstation.Shared._Reserve.Roles;

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class BloodCultistRoleComponent : BaseMindRoleComponent
{
    /// <summary>
    /// The blood cult gamerule that created this cultist.
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid Rule;
}
