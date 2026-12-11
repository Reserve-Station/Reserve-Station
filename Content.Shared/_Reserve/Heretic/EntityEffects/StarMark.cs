using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.EntityEffects;
using Content.Shared.Mobs.Components;
using Content.Shared._Shitcode.Heretic.Systems;
using Content.Shared._Reserve.Heretic.Systems;
using Content.Shared._Reserve.Heretic.Systems.PathSpecific.Cosmos;

namespace Content.Shared._Reserve.Heretic.EntityEffects;

public sealed partial class StarMark : EntityEffectBase<StarMark>;

public sealed partial class StarMarkEffectSystem : EntityEffectSystem<MobStateComponent, StarMark>
{
    [Dependency] private SharedStarMarkSystem _starMark = default!;

    protected override void Effect(Entity<MobStateComponent> ent, ref EntityEffectEvent<StarMark> args)
    {
        _starMark.TryApplyStarMark(ent.AsNullable());
    }
}
