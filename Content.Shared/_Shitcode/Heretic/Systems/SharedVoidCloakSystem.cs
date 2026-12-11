// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared.Clothing.Components;
using Content.Shared.Clothing.EntitySystems;
using Content.Shared.Heretic;
using Content.Shared.Inventory;
using Content.Shared.Inventory.Events;
using Content.Shared.Temperature;
using Robust.Shared.Network;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Goobstation.Common.Religion;
using Content.Goobstation.Common.Heretic;
using Content.Shared._Reserve.Heretic.Events;
using Content.Shared.Heretic.Components;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Reserve.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.Side;
using Content.Shared.Heretic.Prototypes;

namespace Content.Shared._Goobstation.Heretic.Systems;

public abstract partial class SharedVoidCloakSystem : EntitySystem // Reserve: Trauma heretic
{
    // Reserve start: Trauma heretic
    [Dependency] private ClothingSystem _clothing = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    // Reserve end

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnTemperatureModify(Entity<VoidCloakComponent> ent, ref InventoryRelayedEvent<ModifyChangedTemperatureEvent> args)
    {
        if (ent.Comp.Transparent || args.Args.TemperatureDelta > 0f)
            return;

        args.Args.TemperatureDelta = 0f;
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnCheckMagicItem(Entity<VoidCloakComponent> ent, ref InventoryRelayedEvent<CheckMagicItemEvent> args)
    {
        if (!ent.Comp.Transparent)
            args.Args.Handled = true;
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnTerminating(Entity<VoidCloakHoodComponent> ent, ref EntityTerminatingEvent args)
    {
        if (!TryComp(ent, out AttachedClothingComponent? attached))
            return;

        if (TerminatingOrDeleted(attached.AttachedUid))
            return;

        if (!TryComp(attached.AttachedUid, out VoidCloakComponent? comp))
            return;

        MakeCloakVisible(attached.AttachedUid, comp);
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnEntParentChanged(Entity<VoidCloakHoodComponent> ent, ref EntParentChangedMessage args)
    {
        if (!TryComp(ent, out AttachedClothingComponent? attached))
            return;

        if (TerminatingOrDeleted(attached.AttachedUid))
            return;

        if (!TryComp(attached.AttachedUid, out VoidCloakComponent? comp))
            return;

        if (args.Transform.ParentUid == attached.AttachedUid) // If we unequip hood (new parent is cloak)
            MakeCloakVisible(attached.AttachedUid, comp);
        else // If we equip the hood (mew parent is heretic)
            MakeCloakTransparent(attached.AttachedUid, comp);
    }

    private void MakeCloakTransparent(EntityUid cloak, VoidCloakComponent comp)
    {
        comp.Transparent = true;
        _clothing.SetEquippedPrefix(cloak, "transparent-");
        _appearance.SetData(cloak, VoidCloakVisuals.Transparent, true);

        /* Reserve: removed
        if (_net.IsClient)
            return;

        */
        EnsureComp<StripMenuInvisibleComponent>(cloak);
        // Reserve start: Trauma heretic
        UpdateUnholy(cloak, false);
        RemCompDeferred<HereticMagicItemComponent>(cloak);
        Dirty(cloak, comp);
        // Reserve end
        UpdatePressureProtection(cloak, false);
    }

    private void MakeCloakVisible(EntityUid cloak, VoidCloakComponent comp)
    {
        comp.Transparent = false;
        _clothing.SetEquippedPrefix(cloak, null);
        _appearance.SetData(cloak, VoidCloakVisuals.Transparent, false);

        /* Reserve: removed
        if (_net.IsClient)
            return;

        */
        RemCompDeferred<StripMenuInvisibleComponent>(cloak);
        // Reserve start: Trauma heretic
        UpdateUnholy(cloak, true);
        EnsureComp<HereticMagicItemComponent>(cloak);
        Dirty(cloak, comp);
        // Reserve end
        UpdatePressureProtection(cloak, true);
    }

    protected virtual void UpdatePressureProtection(EntityUid cloak, bool enabled)
    {
    }

    // Reserve start: virtual unholy toggle for server UnholyItemComponent
    protected virtual void UpdateUnholy(EntityUid cloak, bool unholy)
    {
    }
    // Reserve end
}
