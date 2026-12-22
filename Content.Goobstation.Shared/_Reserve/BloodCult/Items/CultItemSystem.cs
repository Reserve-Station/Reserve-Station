// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Ghost;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Inventory.Events;
using Content.Shared.Popups;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared._Reserve.Blocking;
using Content.Shared.Throwing;
using Content.Goobstation.Shared.Illusion;
using Robust.Shared.Timing;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Items;

public sealed partial class CultItemSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private EntityQuery<GhostComponent> _ghostQuery = default!;
    [Dependency] private EntityQuery<IllusionComponent> _illusionQuery = default!;

    [SubscribeLocalEvent]
    private void OnActivate(EntityUid uid, CultItemComponent component, ActivateInWorldEvent args)
    {
        Entity<CultItemComponent> item = (uid, component);
        if (CanUse(item, args.User))
            return;

        args.Handled = true;
        KnockdownAndDropItem(item, args.User, "cult-item-component-generic");
    }

    [SubscribeLocalEvent]
    private void OnBeforeThrow(Entity<CultItemComponent> item, ref ThrowItemAttemptEvent args)
    {
        if (CanUse(item, args.User))
            return;

        args.Cancelled = true;
        KnockdownAndDropItem(item, args.User, "cult-item-component-throw-fail");
    }

    [SubscribeLocalEvent]
    private void OnEquipAttempt(EntityUid uid, CultItemComponent component, BeingEquippedAttemptEvent args)
    {
        Entity<CultItemComponent> item = (uid, component);
        if (_timing.ApplyingState || CanUse(item, args.EquipTarget))
            return;

        args.Cancel();
        KnockdownAndDropItem(item, args.EquipTarget, "cult-item-component-equip-fail");
    }

    [SubscribeLocalEvent]
    private void OnMeleeAttempt(Entity<CultItemComponent> item, ref AttemptMeleeEvent args)
    {
        if (CanUse(item, args.User))
            return;

        args.Cancelled = true;
        KnockdownAndDropItem(item, args.User, "cult-item-component-attack-fail");
    }

    [SubscribeLocalEvent]
    private void OnBlockAttempt(Entity<CultItemComponent> item, ref BlockAttemptEvent args)
    {
        if (CanUse(item, args.User))
            return;

        args.Cancelled = true;
        KnockdownAndDropItem(item, args.User, "cult-item-component-block-fail");
    }

    private void KnockdownAndDropItem(Entity<CultItemComponent> item, EntityUid user, LocId message)
    {
        if (_net.IsServer)
            _popup.PopupEntity(Loc.GetString(message), item, user);
        _stun.TryKnockdown(user, item.Comp.KnockdownDuration, true);
        _hands.TryDrop(user, item.Owner);
    }

    private bool CanUse(Entity<CultItemComponent> item, EntityUid uid)
        => item.Comp.AllowUseToEveryone || _ghostQuery.HasComp(uid) || _illusionQuery.HasComp(uid) || _cult.IsCultist(uid);
}
