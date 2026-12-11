using Content.Shared.Clothing;
using Content.Shared.Clothing.Components;
using Content.Shared.Inventory;
using Content.Shared.Item.ItemToggle;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Rust;
using Content.Shared._Shitcode.Heretic.Systems;
using Content.Shared._Reserve.Heretic.Systems;
using Content.Shared._Shitcode.Heretic.Systems.Abilities;

namespace Content.Shared._Reserve.Heretic.Systems.PathSpecific.Rust;

public sealed partial class SalvagedRemainsSystem : EntitySystem
{
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private ItemToggleSystem _toggle = default!;
    [Dependency] private SharedHereticAbilitySystem _ability = default!;
    [Dependency] private SharedHereticSystem _heretic = default!;

    [Dependency] private EntityQuery<SalvagedRemainsComponent> _remainsQuery = default!;
    [Dependency] private EntityQuery<ToggleableClothingComponent> _toggleableQuery = default!;

    [SubscribeLocalEvent]
    private void OnGotUnequipped(Entity<SalvagedRemainsComponent> ent, ref ClothingGotUnequippedEvent args)
    {
        RemCompDeferred<SalvagedRemainsWearerComponent>(args.Wearer);
        Toggle(ent, false, args.Wearer);
    }

    [SubscribeLocalEvent]
    private void OnGotEquipped(Entity<SalvagedRemainsComponent> ent, ref ClothingGotEquippedEvent args)
    {
        EnsureComp<SalvagedRemainsWearerComponent>(args.Wearer);

        if (!_heretic.IsHereticOrGhoul(args.Wearer))
            return;

        Toggle(ent, _ability.IsOnRust(args.Wearer), args.Wearer);
    }

    [SubscribeLocalEvent]
    private void OnMove(Entity<SalvagedRemainsWearerComponent> ent, ref MoveEvent args)
    {
        if (args.OldPosition == args.NewPosition)
            return;

        if (!_inventory.TryGetSlotEntity(ent, "outerClothing", out var uid) ||
            !_remainsQuery.HasComp(uid.Value) || !_heretic.IsHereticOrGhoul(ent))
            return;

        Toggle(uid.Value, _ability.IsOnRust(ent), ent);
    }

    private void Toggle(EntityUid uid, bool state, EntityUid user)
    {
        _toggle.TrySetActive(uid, state, user);

        if (!_toggleableQuery.TryComp(uid, out var toggleable) || toggleable.ClothingUids.Count == 0)
            return;

        foreach (var clothingUid in toggleable.ClothingUids.Keys)
        {
            _toggle.TrySetActive(clothingUid, state, user);
        }
    }
}
