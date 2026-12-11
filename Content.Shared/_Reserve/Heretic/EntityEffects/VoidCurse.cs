using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Heretic.Systems;
using Content.Shared._Shitcode.Heretic.Systems;
using Content.Shared._Reserve.Heretic.Systems;
using Content.Shared._Goobstation.Heretic.Systems;
using Content.Shared.EntityEffects;
using Content.Shared._Reserve.Heretic.Systems.PathSpecific.Void;

namespace Content.Shared._Reserve.Heretic.EntityEffects;

public sealed partial class VoidCurse : EntityEffectBase<VoidCurse>
{
    [DataField]
    public int Stacks = 1;

    public override string? EntityEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => "Inflicts void curse.";
}

public sealed partial class VoidCurseEffectSystem : EntityEffectSystem<TransformComponent, VoidCurse>
{
    [Dependency] private SharedVoidCurseSystem _voidCurse = default!;

    protected override void Effect(Entity<TransformComponent> ent, ref EntityEffectEvent<VoidCurse> args)
    {
        _voidCurse.DoCurse(ent, args.Effect.Stacks);
    }
}
