// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Shitcode.Heretic.Systems;
using Content.Shared._Reserve.Heretic.Systems;
using Content.Shared.Examine;
using Content.Shared.Hands;
using Content.Shared.Inventory;
using Content.Shared.Inventory.Events;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Heretic;
using Content.Shared.Heretic.Components;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components;
using Content.Shared.Heretic.Prototypes;

namespace Content.Shared.Heretic.Systems;

public sealed partial class HereticMagicItemSystem : EntitySystem // Reserve: Trauma heretic
{
    [Dependency] private SharedHereticSystem _heretic = default!; // Reserve: Trauma heretic

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<HereticMagicItemComponent, CheckMagicItemEvent>(OnCheckMagicItem);
        SubscribeLocalEvent<HereticMagicItemComponent, HeldRelayedEvent<CheckMagicItemEvent>>(OnCheckMagicItem);
        SubscribeLocalEvent<HereticMagicItemComponent, InventoryRelayedEvent<CheckMagicItemEvent>>(OnCheckMagicItem);
        SubscribeLocalEvent<HereticMagicItemComponent, ExaminedEvent>(OnMagicItemExamine);
        SubscribeLocalEvent<HereticMagicItemComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<HereticMagicItemComponent, GotUnequippedEvent>(OnUnequip);
        SubscribeLocalEvent<HereticMagicItemComponent, GotUnequippedHandEvent>(OnUnequipHand);
    }

    private void OnUnequipHand(Entity<HereticMagicItemComponent> ent, ref GotUnequippedHandEvent args)
    {
        RaiseLostFocusEvent(args.User);
    }

    private void OnUnequip(Entity<HereticMagicItemComponent> ent, ref GotUnequippedEvent args)
    {
        RaiseLostFocusEvent(args.Equipee); // Reserve: Trauma heretic
    }

    private void OnShutdown(Entity<HereticMagicItemComponent> ent, ref ComponentShutdown args)
    {
        var parent = Transform(ent).ParentUid;

        if (TerminatingOrDeleted(parent))
            return;

        RaiseLostFocusEvent(parent);
    }

    private void RaiseLostFocusEvent(EntityUid uid)
    {
        var checkEv = new CheckMagicItemEvent();
        RaiseLocalEvent(uid, checkEv);
        if (checkEv.Handled)
            return;

        var ev = new HereticLostFocusEvent();
        RaiseLocalEvent(uid, ref ev);
    }

    private void OnCheckMagicItem(Entity<HereticMagicItemComponent> ent, ref CheckMagicItemEvent args)
        => args.Handled = true;
    private void OnCheckMagicItem(Entity<HereticMagicItemComponent> ent, ref HeldRelayedEvent<CheckMagicItemEvent> args)
        => args.Args.Handled = true;
    private void OnCheckMagicItem(Entity<HereticMagicItemComponent> ent, ref InventoryRelayedEvent<CheckMagicItemEvent> args) // Reserve: Trauma heretic
        => args.Args.Handled = true;

    private void OnMagicItemExamine(Entity<HereticMagicItemComponent> ent, ref ExaminedEvent args)
    {
        if (!_heretic.TryGetHereticComponent(args.Examiner, out _, out _))
            return;

        args.PushMarkup(Loc.GetString("heretic-magicitem-examine"));
    }
}
