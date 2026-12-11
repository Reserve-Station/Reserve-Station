// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.ShortConstruction;
using Content.Shared._White.RadialSelector;
using Content.Shared.UserInterface;
using Robust.Server.GameObjects;

namespace Content.Server._Reserve.Antags.BloodCult.ShortConstruction;

/// <summary>
/// Populates and manages the radial selector UI state for <see cref="BloodCultShortConstructionComponent"/>.
/// </summary>
public sealed class BloodCultShortConstructionSystem : EntitySystem
{
    [Dependency] private readonly UserInterfaceSystem _ui = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BloodCultShortConstructionComponent, BeforeActivatableUIOpenEvent>(BeforeUiOpen);
        SubscribeLocalEvent<BloodCultShortConstructionComponent, RadialSelectorSelectedMessage>(OnItemSelected);
    }

    private void BeforeUiOpen(Entity<BloodCultShortConstructionComponent> ent, ref BeforeActivatableUIOpenEvent args)
    {
        var state = new RadialSelectorState(ent.Comp.Entries);
        _ui.SetUiState(ent.Owner, RadialSelectorUiKey.Key, state);
    }

    private void OnItemSelected(Entity<BloodCultShortConstructionComponent> ent, ref RadialSelectorSelectedMessage args)
    {
        if (!HasComp<BloodCultistComponent>(args.Actor))
            return;

        if (ShouldCloseUi(ent.Comp.Entries, args.SelectedItem) == true)
            _ui.CloseUi(ent.Owner, RadialSelectorUiKey.Key, args.Actor);
    }

    private static bool? ShouldCloseUi(List<RadialSelectorEntry> entries, string selectedItem)
    {
        foreach (var entry in entries)
        {
            if (entry.Prototype == selectedItem)
                return entry.CloseUiOnSelect;

            if (entry.Category != null && ShouldCloseUi(entry.Category.Entries, selectedItem) is { } close)
                return close;
        }

        return null;
    }
}
