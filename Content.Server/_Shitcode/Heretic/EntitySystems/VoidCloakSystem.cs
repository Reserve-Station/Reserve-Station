// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Shared.Religion;
using Content.Server.Atmos.Components;
using Content.Server.GameTicking.Rules;
using Content.Server._Reserve.Heretic.Components;
using Content.Server._Reserve.Heretic.Components.PathSpecific;
using Content.Server._Reserve.Heretic.Systems;
using Content.Server._Reserve.Heretic.Systems.PathSpecific;
using Content.Server.Heretic.Components;
using Content.Server.Heretic.Components.PathSpecific;
using Content.Server.Heretic.EntitySystems.PathSpecific;
using Content.Shared.Heretic;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared.Inventory;
using Content.Shared._Reserve.Heretic.Components.Side;
using Content.Shared._Reserve.Heretic.Systems.Side;

using Content.Shared._Goobstation.Heretic.Systems;

namespace Content.Server.Heretic.EntitySystems;

/* Reserve: removed
public sealed class VoidCloakSystem : SharedVoidCloakSystem
*/
public sealed partial class VoidCloakSystem : SharedVoidCloakSystem // Reserve: Trauma heretic
{
/* Reserve: removed
    [Dependency] private readonly InventorySystem _inventory = default!;
*/
    [Dependency] private InventorySystem _inventory = default!; // Reserve: Trauma heretic

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<InventoryComponent, GetPressureProtectionValuesEvent>(OnGetPressureProtectionValues);
    }

/* Reserve: removed
    private void OnGetPressureProtectionValues(Entity<InventoryComponent> ent, ref GetPressureProtectionValuesEvent args)
*/
    // Reserve start: Trauma heretic
    private void OnGetPressureProtectionValues(Entity<InventoryComponent> ent,
        ref GetPressureProtectionValuesEvent args)
    // Reserve end
    {
        if (!_inventory.TryGetSlotEntity(ent, "outerClothing", out var entity, ent.Comp))
            return;

        if (!TryComp(entity, out VoidCloakComponent? cloak) || cloak.Transparent)
            return;

        args.LowPressureMultiplier *= 1000f;
    }

    protected override void UpdatePressureProtection(EntityUid cloak, bool enabled)
    {
        base.UpdatePressureProtection(cloak, enabled);

        // This updates pressure protection in barotrauma system
        if (enabled)
            EnsureComp<PressureProtectionComponent>(cloak);
        else
            RemCompDeferred<PressureProtectionComponent>(cloak);
    }

    // Reserve start: toggle UnholyItemComponent on server
    protected override void UpdateUnholy(EntityUid cloak, bool unholy)
    {
        if (unholy)
            EnsureComp<UnholyItemComponent>(cloak);
        else
            RemCompDeferred<UnholyItemComponent>(cloak);
    }
    // Reserve end
} // Reserve: Trauma heretic
