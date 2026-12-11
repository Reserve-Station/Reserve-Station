// Based on wwdpublic (White Dream) Blood Cult
using Content.Client.Construction;
using Content.Shared._Reserve.Antags.BloodCult.ShortConstruction;
using Content.Shared._White.RadialSelector;
using Content.Shared.Construction.Prototypes;
using Robust.Client.Placement;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client._Reserve.Antags.BloodCult.ShortConstruction;

/// <summary>
/// Handles radial quick-crafting selections on the client for <see cref="BloodCultShortConstructionComponent"/>.
/// </summary>
public sealed class BloodCultShortConstructionSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _gameTiming = default!;
    [Dependency] private readonly IPlacementManager _placement = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;

    [Dependency] private readonly ConstructionSystem _construction = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BloodCultShortConstructionComponent, RadialSelectorSelectedMessage>(OnItemReceived);
    }

    private void OnItemReceived(Entity<BloodCultShortConstructionComponent> ent, ref RadialSelectorSelectedMessage args)
    {
        if (!_proto.TryIndex(args.SelectedItem, out ConstructionPrototype? prototype) ||
            !_gameTiming.IsFirstTimePredicted)
            return;

        if (prototype.Type == ConstructionType.Item)
        {
            _construction.TryStartItemConstruction(prototype.ID);
            return;
        }

        var hijack = new ConstructionPlacementHijack(_construction, prototype);

        _placement.BeginPlacing(new PlacementInformation
            {
                IsTile = false,
                PlacementOption = prototype.PlacementMode
            },
            hijack);
    }
}
