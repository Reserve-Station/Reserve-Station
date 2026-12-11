using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.EntityEffects;
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Mind;
using Content.Shared.Mobs.Components;
using Content.Shared._Shitcode.Heretic.Systems.Abilities;

namespace Content.Shared._Reserve.Heretic.EntityEffects;

public sealed partial class CreateFleshMimic : EntityEffectBase<CreateFleshMimic>
{
    [DataField]
    public bool GiveBlade;

    [DataField]
    public bool MakeGhostRole = true;

    [DataField]
    public FixedPoint2 Health = 25;
}

public sealed partial class CreateFleshMimicEffectSystem : EntityEffectSystem<MobStateComponent, CreateFleshMimic>
{
    [Dependency] private SharedHereticAbilitySystem _ability = default!;
    [Dependency] private SharedMindSystem _mind = default!;

    protected override void Effect(Entity<MobStateComponent> entity, ref EntityEffectEvent<CreateFleshMimic> args)
    {
        if (args.User is not { } user || !_mind.TryGetMind(user, out var userMind, out _))
            return;

        _ability.CreateFleshMimic(entity,
            user,
            GetNetEntity(userMind).Id,
            args.Effect.GiveBlade,
            args.Effect.MakeGhostRole,
            args.Effect.Health,
            null,
            true);
    }
}
