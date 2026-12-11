using Content.Shared._Reserve.Antags.BloodCult.Components;
using Content.Shared.Construction;
using Content.Shared.Construction.Conditions;
using JetBrains.Annotations;
using Robust.Shared.Map;

namespace Content.Shared._Reserve.Antags.BloodCult.Construction;

[UsedImplicitly]
[DataDefinition]
public sealed partial class NoPylonsNearbyCondition : IConstructionCondition
{
    [DataField]
    public float Range = 10f;

    public bool Condition(EntityUid user, EntityCoordinates location, Direction direction)
    {
        var entManager = IoCManager.Resolve<IEntityManager>();
        var lookup = entManager.EntitySysManager.GetEntitySystem<EntityLookupSystem>();
        var pylons = new HashSet<Entity<PylonComponent>>();
        lookup.GetEntitiesInRange(location, Range, pylons);
        return pylons.Count == 0;
    }

    public ConstructionGuideEntry GenerateGuideEntry()
    {
        return new ConstructionGuideEntry
        {
            Localization = "construction-step-condition-no-pylons-nearby"
        };
    }
}
