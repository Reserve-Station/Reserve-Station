// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Server.Ghost.Roles.Components;
using Content.Goobstation.Shared._Reserve.BloodCult.Constructs.SoulShard;

namespace Content.Server._Reserve.BloodCult.Constructs;

public sealed partial class ServerSoulShardSystem : SoulShardSystem
{
    protected override void PurifyGhostRole(EntityUid uid)
    {
        if (!TryComp<GhostRoleComponent>(uid, out var role))
            return;

        role.RoleName = "ghost-role-information-purified-soul-shard-name";
        role.RoleDescription = "ghost-role-information-purified-soul-shard-description";
        role.RoleRules = "ghost-role-information-purified-soul-shard-rules";
    }
}
