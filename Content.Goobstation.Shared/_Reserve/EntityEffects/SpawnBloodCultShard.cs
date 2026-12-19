// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.EntityEffects;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.Constructs.SoulShard;

namespace Content.Goobstation.Shared._Reserve.EntityEffects;

/// <summary>
/// Spawns cult shard
/// </summary>
public sealed partial class SpawnBloodCultShard : EntityEffectBase<SpawnBloodCultShard>;

public sealed partial class SpawnBloodCultShardEntityEffectSystem : EntityEffectSystem<TransformComponent, SpawnBloodCultShard>
{
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private SoulShardSystem _shard = default!;

    protected override void Effect(Entity<TransformComponent> ent, ref EntityEffectEvent<SpawnBloodCultShard> args)
    {
        if (_cult.GetRule(ent.Owner) is not { } rule)
            return;

        _shard.SpawnShard(ent.Comp.Coordinates, rule);
    }
}
