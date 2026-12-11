using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.EntityEffects;
using Content.Shared._Goobstation.Heretic.Systems;
using Content.Shared._Reserve.Heretic.Systems.PathSpecific.Blade;

namespace Content.Shared._Reserve.Heretic.EntityEffects;

public sealed partial class AddUserProtectiveBlade : EntityEffectBase<AddUserProtectiveBlade>;

public sealed partial class AddProtectiveBladeEffectSystem : EntityEffectSystem<TransformComponent, AddUserProtectiveBlade>
{
    [Dependency] private ProtectiveBladeSystem _pblade = default!;

    protected override void Effect(Entity<TransformComponent> entity, ref EntityEffectEvent<AddUserProtectiveBlade> args)
    {
        if (args.User is not { } user)
            return;

        _pblade.AddProtectiveBlade(user, user);
    }
}
