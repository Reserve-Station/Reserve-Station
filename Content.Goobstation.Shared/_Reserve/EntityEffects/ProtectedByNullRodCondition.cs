// SPDX-License-Identifier: AGPL-3.0-or-later
using Content.Goobstation.Common.Religion;
using Content.Shared.EntityConditions;
using Robust.Shared.Prototypes;

namespace Content.Goobstation.Shared._Reserve.EntityEffects;

public sealed partial class ProtectedByNullRodEntityConditionSystem : EntityConditionSystem<MetaDataComponent, ProtectedByNullRodCondition>
{
    protected override void Condition(Entity<MetaDataComponent> entity, ref EntityConditionEvent<ProtectedByNullRodCondition> args)
    {
        var attempt = new BeforeCastTouchSpellEvent(entity, false);
        RaiseLocalEvent(entity, attempt, true);
        args.Result = attempt.Cancelled;
    }
}

public sealed partial class ProtectedByNullRodCondition : EntityConditionBase<ProtectedByNullRodCondition>
{
    public override string EntityConditionGuidebookText(IPrototypeManager prototype)
        => Loc.GetString(Inverted ? "entity-condition-guidebook-nullrod-not-protected" : "entity-condition-guidebook-nullrod-protected");
}
