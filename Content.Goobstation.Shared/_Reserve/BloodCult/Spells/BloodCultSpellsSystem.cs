// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Goobstation.Common.Religion;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.ActionBlocker;
using Content.Shared.Actions;
using Content.Shared.Actions.Components;
using Content.Shared.Actions.Events;
using Content.Shared.Charges.Systems;
using Content.Shared.Body.Components;
using Content.Shared.Cuffs;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.FixedPoint;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Mind;
using Content.Shared.Popups;
using Content.Shared.Random.Helpers;
using Content.Shared.StatusEffect;
using Content.Shared.Speech.Muting;
using Content.Shared.Stunnable;
using Content.Goobstation.Shared._Reserve.BloodCult.Deconvert;
using Content.Goobstation.Shared._Reserve.BloodCult.Empower;
using Robust.Shared.Timing;
using System.Linq;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Spells;

public sealed partial class BloodCultSpellsSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private SharedMindSystem _mind = default!;
    [Dependency] private DamageableSystem _damage = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private ActionContainerSystem _actionContainer = default!;
    [Dependency] private SharedChargesSystem _charges = default!;
    [Dependency] private SharedCuffableSystem _cuffable = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private StatusEffectsSystem _status = default!;
    [Dependency] private EntityQuery<BloodstreamComponent> _bloodQuery = default!;

    private const string Muted = "Muted";
    private static readonly ProtoId<DamageTypePrototype> Slash = "Slash";

    #region Event Handlers

    [SubscribeLocalEvent]
    private void OnStartup(Entity<BloodCultSpellsComponent> ent, ref ComponentStartup args)
    {
        _ui.SetUi(ent.Owner, CultSpellsUiKey.Key, new InterfaceData("CultSpellsBUI", 0f, false));
    }

    [SubscribeLocalEvent]
    private void OnCultSpellAttempt(Entity<CultSpellComponent> ent, ref ActionAttemptEvent args)
    {
        var user = args.User;
        if (args.Cancelled || _blocker.CanSpeak(user))
            return;

        if (_net.IsServer)
            _popup.PopupEntity(Loc.GetString("cult-spell-cannot-speak"), user, user, PopupType.MediumCaution);
        args.Cancelled = true;
    }

    [SubscribeLocalEvent]
    private void OnCultSpellValidate(Entity<CultSpellComponent> ent, ref ActionValidateEvent args)
    {
        if (args.Invalid)
            return;

        if (!_cult.IsCultist(args.User))
        {
            args.Invalid = true;
            return;
        }

        if (HasComp<BloodCultDeconvertComponent>(args.User))
        {
            args.Invalid = true;
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-spell-holy-water"), args.User, args.User, PopupType.MediumCaution);
            return;
        }

        if (args.Input.EntityTarget is not { } netTarget)
            return;

        var target = GetEntity(netTarget);

        // SharedActionsSystem can return without marking an invalid entity target as rejected.
        if (TryComp<EntityTargetActionComponent>(ent, out var targetAction) &&
            targetAction.Event is BloodCultTwistedConstructionEvent &&
            !_actions.ValidateEntityTarget(args.User, target, (ent.Owner, targetAction)))
        {
            args.Invalid = true;
            return;
        }

        if (ent.Comp.BypassProtection)
            return;

        var ev = new BeforeCastTouchSpellEvent(target);
        RaiseLocalEvent(target, ev, true);
        args.Invalid = ev.Cancelled;
    }

    [SubscribeLocalEvent]
    private void OnShutdown(Entity<BloodCultSpellsComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        _ui.CloseUi(ent.Owner, CultSpellsUiKey.Key);
        foreach (var spell in ent.Comp.ActiveSpells.ToArray())
        {
            ConsumePreparedSpell(spell);
        }
    }

    [SubscribeLocalEvent]
    private void OnActionRemoved(Entity<BloodCultSpellsComponent> ent, ref ActionRemovedEvent args)
    {
        if (ent.Comp.LifeStage > ComponentLifeStage.Running)
            return;

        if (ent.Comp.ActiveSpells.Remove(args.Action))
            Dirty(ent);
    }

    [SubscribeLocalEvent(after: [typeof(SharedChargesSystem)])]
    private void OnSpellPerformed(Entity<CultSpellComponent> ent, ref ActionPerformedEvent args)
    {
        if (_charges.GetCurrentCharges(ent.Owner) <= 0)
            ConsumePreparedSpell(ent.Owner);
    }

    [SubscribeLocalEvent]
    private void OnSpellTerminating(Entity<CultSpellComponent> ent, ref EntityTerminatingEvent args)
    {
        UntrackPreparedSpell(ent.Owner);
    }

    [SubscribeLocalEvent]
    private void OnSpellSelected(Entity<BloodCultSpellsComponent> ent, ref CultSpellSelectedMessage args)
    {
        var user = args.Actor;
        var i = args.Index;
        if (!CanPrepare(ent, user) || i < 0 || i >= ent.Comp.AvailableActions.Count)
            return;

        // can't do blood magic in a robot or pai
        if (!_bloodQuery.HasComp(user))
        {
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-spell-no-blood"), user, user, PopupType.LargeCaution);
            return;
        }

        var time = ent.Comp.SpellCreationTime;
        var limit = ent.Comp.SpellsLimit;
        if (TryComp<BloodCultEmpoweredComponent>(user, out var empowered))
        {
            time *= empowered.SpellCreationTimeMultiplier;
            limit += empowered.ExtraSpells;
        }

        PruneInactiveSpells(ent);
        var id = ent.Comp.AvailableActions[i];
        var count = ent.Comp.ActiveSpells.Count;
        if (count >= limit)
        {
            if (GetActiveSpell(ent, id) is { } action)
            {
                if (_net.IsServer)
                    _popup.PopupEntity(Loc.GetString("cult-spell-forgotten"), user, user);
                ConsumePreparedSpell(action);
                return;
            }

            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-spell-limit"), user, user, PopupType.MediumCaution);
            return;
        }

        var createSpellEvent = new CreateSpellDoAfterEvent(id);
        var doAfter = new DoAfterArgs(EntityManager,
            args.Actor,
            time,
            createSpellEvent,
            eventTarget: ent)
        {
            BreakOnMove = true,
            BlockDuplicate = true
        };

        if (_doAfter.TryStartDoAfter(doAfter))
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-spell-prepare-start"), user, user, PopupType.MediumCaution);
    }

    [SubscribeLocalEvent]
    private void OnSpellCreated(Entity<BloodCultSpellsComponent> ent, ref CreateSpellDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled)
            return;

        var user = args.User;
        var limit = ent.Comp.SpellsLimit;
        if (TryComp<BloodCultEmpoweredComponent>(user, out var empower))
            limit += empower.ExtraSpells;

        PruneInactiveSpells(ent);
        if (!CanPrepare(ent, user) || !ent.Comp.AvailableActions.Contains(args.ActionProtoId)
            || ent.Comp.ActiveSpells.Count >= limit)
            return;

        if (_actions.AddAction(user, args.ActionProtoId, container: ent) is not { } action)
            return;

        var damage = ent.Comp.SpellCreatingDamage;
        if (TryComp<BloodCultEmpoweredComponent>(user, out var empowered))
            damage *= empowered.SpellCreationDamageMultiplier;

        var damageSpec = new DamageSpecifier()
        {
            DamageDict = new()
            {
                { Slash, damage }
            },
        };

        var targetArm = ChooseTargetArm(user);
        _damage.ChangeDamage(user, damageSpec, targetPart: targetArm, canMiss: false);

        if (_net.IsServer)
            _popup.PopupEntity(Loc.GetString("cult-spell-prepared", ("name", Name(action))), user, user, PopupType.Medium);
        // The container is the mind. Temporary actions would be deleted when detached from a body during mind transfer.
        ent.Comp.ActiveSpells.Add(action);
        args.Handled = true;
        Dirty(ent);
    }

    #endregion

    #region SpellsHandlers

    [SubscribeLocalEvent]
    private void OnShackles(BloodCultShacklesEvent ev)
    {
        if (ev.Handled || !_cult.IsCultist(ev.Performer)
            || !HasComp<StunnedComponent>(ev.Target))
            return;

        var cuffs = PredictedSpawnAtPosition(ev.ShacklesProto, Transform(ev.Target).Coordinates);
        if (!_cuffable.TryAddNewCuffs(ev.Target, ev.Performer, cuffs))
        {
            Del(cuffs);
            return;
        }

        _stun.TryKnockdown(ev.Target, ev.KnockdownDuration, true);
        _status.TryAddStatusEffect<MutedComponent>(ev.Target, Muted, ev.MuteDuration, true);
        ev.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnSummonAura(BloodCultSummonAuraEvent ev)
    {
        if (ev.Handled)
            return;

        var user = ev.Performer;
        if (!_hands.TryGetEmptyHand(user, out var hand))
        {
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-spell-no-free-hand"), user, user, PopupType.MediumCaution);
            return;
        }

        var aura = PredictedSpawnAtPosition(ev.Aura, Transform(user).Coordinates);
        if (!_hands.TryPickup(user, aura, hand, checkActionBlocker: false))
        {
            Del(aura);
            return;
        }

        // Only a successful pickup consumes a charge and starts the action cooldown.
        ev.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnSummonEquipment(SummonEquipmentEvent ev)
    {
        if (ev.Handled)
            return;

        var coords = Transform(ev.Performer).Coordinates;
        foreach (var (slot, protoId) in ev.Prototypes)
        {
            var entity = PredictedSpawnAtPosition(protoId, coords);
            _hands.TryPickupAnyHand(ev.Performer, entity);
            _inventory.TryUnequip(ev.Performer, slot);
            _inventory.TryEquip(ev.Performer, entity, slot, force: true);
        }

        ev.Handled = true;
    }

    #endregion

    #region Helpers

    private bool CanPrepare(Entity<BloodCultSpellsComponent> ent, EntityUid user)
        => _mind.GetMind(user) == ent.Owner && _cult.IsCultist(user)
            && _blocker.CanConsciouslyPerformAction(user) && !HasComp<BloodCultDeconvertComponent>(user);

    public void ConsumePreparedSpell(EntityUid action)
    {
        if (TerminatingOrDeleted(action))
            return;

        UntrackPreparedSpell(action);
        _actionContainer.RemoveAction(action);
        QueueDel(action);
    }

    private void UntrackPreparedSpell(EntityUid action)
    {
        if (!TryComp<ActionComponent>(action, out var actionComp) || actionComp.Container is not { } mind
            || !TryComp<BloodCultSpellsComponent>(mind, out var spells) || !spells.ActiveSpells.Remove(action))
            return;

        Dirty(mind, spells);
    }

    private void PruneInactiveSpells(Entity<BloodCultSpellsComponent> ent)
    {
        if (ent.Comp.ActiveSpells.RemoveWhere(action => TerminatingOrDeleted(action)
            || !TryComp<ActionComponent>(action, out var comp) || comp.Container != ent.Owner) > 0)
            Dirty(ent);
    }

    private EntityUid? GetActiveSpell(Entity<BloodCultSpellsComponent> ent, string id)
    {
        foreach (var action in ent.Comp.ActiveSpells)
        {
            if (id == Prototype(action)?.ID)
                return action;
        }

        return null;
    }


    public TargetBodyPart ChooseTargetArm(EntityUid uid)
    {
        var targetArm = TargetBodyPart.LeftArm;
        if (SharedRandomExtensions.PredictedProb(_timing, .5f, GetNetEntity(uid)))
            targetArm = TargetBodyPart.RightArm;

        return targetArm;
    }

    #endregion
}
