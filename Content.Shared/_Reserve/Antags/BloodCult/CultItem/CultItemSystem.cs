// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared.Blocking;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Inventory.Events;
using Content.Shared.Popups;
using Content.Shared.Projectiles;
using Content.Shared.Stunnable;
using Content.Shared.Throwing;
using Content.Shared.Toggleable;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Whitelist;

namespace Content.Shared._Reserve.Antags.BloodCult.CultItem;

/// <summary>
/// Prevents non-cultists from activating, equipping, throwing, attacking, or blocking with cult items.
/// </summary>
public sealed class CultItemSystem : EntitySystem
{
    [Dependency] private readonly EntityWhitelistSystem _entityWhitelist = default!;
    [Dependency] private readonly SharedHandsSystem _hands = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly SharedStunSystem _stun = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CultItemComponent, ActivateInWorldEvent>(OnActivate);
        SubscribeLocalEvent<CultItemComponent, UseInHandEvent>(OnUseInHand);
        SubscribeLocalEvent<CultItemComponent, BeforeThrowEvent>(OnBeforeThrow);
        SubscribeLocalEvent<CultItemComponent, BeingEquippedAttemptEvent>(OnEquipAttempt);
        SubscribeLocalEvent<CultItemComponent, AttemptMeleeEvent>(OnMeleeAttempt);
        SubscribeLocalEvent<CultItemComponent, ToggleActionEvent>(OnToggleBlock, before: [typeof(BlockingSystem)]);
    }

    private void OnActivate(Entity<CultItemComponent> ent, ref ActivateInWorldEvent args)
    {
        if (_entityWhitelist.IsWhitelistPass(ent.Comp.Whitelist, args.User))
            return;

        args.Handled = true;
        KnockdownAndDropItem(ent, args.User, Loc.GetString("cult-item-component-generic"));
    }

    private void OnUseInHand(Entity<CultItemComponent> ent, ref UseInHandEvent args)
    {
        if (_entityWhitelist.IsWhitelistPass(ent.Comp.Whitelist, args.User) ||
            // Allow non-cultists to remove embedded cultist weapons and get knocked down afterwards on pickup
            TryComp<EmbeddableProjectileComponent>(ent.Owner, out var embeddable) && embeddable.EmbeddedIntoUid != null)
            return;

        args.Handled = true;
        KnockdownAndDropItem(ent, args.User, Loc.GetString("cult-item-component-generic"));
    }

    private void OnBeforeThrow(Entity<CultItemComponent> ent, ref BeforeThrowEvent args)
    {
        if (_entityWhitelist.IsWhitelistPass(ent.Comp.Whitelist, args.PlayerUid))
            return;

        args.Cancelled = true;
        KnockdownAndDropItem(ent, args.PlayerUid, Loc.GetString("cult-item-component-throw-fail"));
    }

    private void OnEquipAttempt(Entity<CultItemComponent> ent, ref BeingEquippedAttemptEvent args)
    {
        if (!_entityWhitelist.IsWhitelistPass(ent.Comp.Whitelist, args.Equipee))
        {
            args.Cancel();
            KnockdownAndDropItem(ent, args.Equipee, Loc.GetString("cult-item-component-equip-fail"));
            return;
        }

        if (args.EquipTarget != args.Equipee && !_entityWhitelist.IsWhitelistPass(ent.Comp.Whitelist, args.EquipTarget))
            args.Cancel();
    }

    private void OnMeleeAttempt(Entity<CultItemComponent> ent, ref AttemptMeleeEvent args)
    {
        if (_entityWhitelist.IsWhitelistPass(ent.Comp.Whitelist, args.User))
            return;

        args.Cancelled = true;
        KnockdownAndDropItem(ent, args.User, Loc.GetString("cult-item-component-attack-fail"));
    }

    private void OnToggleBlock(Entity<CultItemComponent> ent, ref ToggleActionEvent args)
    {
        if (args.Handled || !HasComp<BlockingComponent>(ent))
            return;

        if (_entityWhitelist.IsWhitelistPass(ent.Comp.Whitelist, args.Performer))
            return;

        args.Handled = true;
        KnockdownAndDropItem(ent, args.Performer, Loc.GetString("cult-item-component-block-fail"));
    }

    private void KnockdownAndDropItem(Entity<CultItemComponent> ent, EntityUid user, string message)
    {
        _popup.PopupPredicted(message, ent, user);
        _stun.TryKnockdown(user, ent.Comp.KnockdownDuration, true);
        _hands.TryDrop(user, ent);
    }
}
