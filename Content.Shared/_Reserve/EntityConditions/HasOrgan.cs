using Content.Shared._Shitmed.Body.Organ;
using Content.Shared.Body.Components;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.EntityConditions;
using Robust.Shared.Prototypes;

namespace Content.Shared._Reserve.EntityConditions;

public sealed partial class HasOrgan : EntityConditionBase<HasOrgan>
{
    [DataField(required: true)]
    public string OrganCategory = string.Empty;

    [DataField]
    public EntityCondition[]? Conditions;

    public override string EntityConditionGuidebookText(IPrototypeManager prototype)
        => string.Empty;
}

public sealed partial class HasOrganConditionSystem : EntityConditionSystem<BodyComponent, HasOrgan>
{
    [Dependency] private readonly SharedBodySystem _body = default!;
    [Dependency] private readonly SharedEntityConditionsSystem _conditions = default!;

    protected override void Condition(Entity<BodyComponent> entity, ref EntityConditionEvent<HasOrgan> args)
    {
        args.Result = args.Condition.OrganCategory switch
        {
            "Head" => CheckHead(entity, args.Condition.Conditions),
            "Heart" => CheckHeart(entity, args.Condition.Conditions),
            _ => false,
        };
    }

    private bool CheckHead(Entity<BodyComponent> entity, EntityCondition[]? conditions)
    {
        foreach (var part in _body.GetBodyChildrenOfType(entity.Owner, BodyPartType.Head, entity.Comp))
        {
            if (conditions == null || _conditions.TryConditions(part.Id, conditions))
                return true;
        }

        return false;
    }

    private bool CheckHeart(Entity<BodyComponent> entity, EntityCondition[]? conditions)
    {
        foreach (var heart in _body.GetBodyOrganEntityComps<HeartComponent>((entity.Owner, entity.Comp)))
        {
            if (conditions == null || _conditions.TryConditions(heart.Owner, conditions))
                return true;
        }

        return false;
    }
}
