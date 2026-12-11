using Content.Shared.EntityConditions;
using Content.Shared.Mind.Components;
using Robust.Shared.Prototypes;

namespace Content.Shared._Reserve.EntityConditions;

public sealed partial class HadMindCondition : EntityConditionBase<HadMindCondition>
{
    public override string EntityConditionGuidebookText(IPrototypeManager prototype)
        => string.Empty;
}

public sealed partial class HadMindConditionSystem : EntityConditionSystem<MindContainerComponent, HadMindCondition>
{
    protected override void Condition(Entity<MindContainerComponent> ent, ref EntityConditionEvent<HadMindCondition> args)
    {
        args.Result = ent.Comp.HasMind || ent.Comp.LastMindStored != null;
    }
}
