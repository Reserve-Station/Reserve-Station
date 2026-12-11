using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.EntityEffects;
using Content.Shared.Rejuvenate;

namespace Content.Shared._Reserve.Heretic.Rituals.EntityEffects;

public sealed class RejuvenateEffectSystem : EntityEffectSystem<MetaDataComponent, Rejuvenate>
{
    protected override void Effect(Entity<MetaDataComponent> entity, ref EntityEffectEvent<Rejuvenate> args)
    {
        RaiseLocalEvent(entity, new RejuvenateEvent(args.Effect.Uncuff, args.Effect.ResetActions));
    }
}

public sealed partial class Rejuvenate : EntityEffectBase<Rejuvenate>
{
    [DataField]
    public bool ResetActions = true;

    [DataField]
    public bool Uncuff = true;
}
