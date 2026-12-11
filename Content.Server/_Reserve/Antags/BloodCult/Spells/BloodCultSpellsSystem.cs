// Based on wwdpublic (White Dream) Blood Cult
using Content.Goobstation.Common.Religion;
using Content.Server.Actions;
using Content.Server.Chat.Systems;
using Content.Server.DoAfter;
using Content.Server.Emp;
using Content.Server.Hands.Systems;
using Content.Server.Popups;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.Spells;
using Content.Shared._White.RadialSelector;
using Content.Shared.ActionBlocker;
using Content.Shared.Actions;
using Content.Shared.Actions.Components;
using Content.Shared.Actions.Events;
using Content.Shared.Clothing.Components;
using Content.Shared.DoAfter;
using Content.Shared.Inventory;
using Content.Shared.Mindshield.Components;
using Content.Shared.Popups;
using Content.Shared.StatusEffect;
using Content.Shared.Verbs;
using Robust.Server.GameObjects;
using Robust.Shared.Utility;

namespace Content.Server._Reserve.Antags.BloodCult.Spells;

public sealed class BloodCultSpellsSystem : EntitySystem
{
    [Dependency] private readonly ActionBlockerSystem _actionBlocker = default!;
    [Dependency] private readonly ActionsSystem _actions = default!;
    [Dependency] private readonly ChatSystem _chat = default!;
    [Dependency] private readonly DoAfterSystem _doAfter = default!;
    [Dependency] private readonly EmpSystem _empSystem = default!;
    [Dependency] private readonly HandsSystem _hands = default!;
    [Dependency] private readonly InventorySystem _inventory = default!;
    [Dependency] private readonly TransformSystem _transform = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
#pragma warning disable CS0618
    [Dependency] private readonly StatusEffectsSystem _statusEffects = default!;
#pragma warning restore CS0618
    [Dependency] private readonly UserInterfaceSystem _ui = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BaseCultSpellComponent, MapInitEvent>(OnSpellStartup);
        SubscribeLocalEvent<BaseCultSpellComponent, ActionAttemptEvent>(OnCultSpellAttempt);
        SubscribeLocalEvent<BaseCultSpellComponent, ActionValidateEvent>(OnCultSpellValidate);
        SubscribeLocalEvent<BaseCultSpellComponent, ComponentShutdown>(OnSpellShutdown);

        SubscribeLocalEvent<BloodCultSpellsHolderComponent, ComponentStartup>(OnComponentStartup);
        SubscribeLocalEvent<BloodCultSpellsHolderComponent, GetVerbsEvent<ExamineVerb>>(OnGetVerbs);
        SubscribeLocalEvent<BloodCultSpellsHolderComponent, RadialSelectorSelectedMessage>(OnSpellSelected);
        SubscribeLocalEvent<BloodCultSpellsHolderComponent, CreateSpellDoAfterEvent>(OnSpellCreated);

        SubscribeLocalEvent<BloodCultEmpEvent>(OnEmp);
        SubscribeLocalEvent<SummonEquipmentEvent>(OnSummonEquipment);
        SubscribeLocalEvent<BloodCultTeleportEvent>(OnSpeakSpell, after: [typeof(BloodCultTeleportSpellSystem)]);
        SubscribeLocalEvent<BloodCultTwistedConstructionEvent>(OnSpeakSpell, after: [typeof(TwistedConstructionSystem)]);
    }

    #region BaseHandlers

    private void OnSpellStartup(Entity<BaseCultSpellComponent> action, ref MapInitEvent args)
    {
        if (TryComp<ActionComponent>(action, out var actionComp) && actionComp.UseDelay is not null)
            _actions.StartUseDelay((action.Owner, actionComp));
    }

    private void OnCultSpellAttempt(Entity<BaseCultSpellComponent> spell, ref ActionAttemptEvent args)
    {
        if (args.Cancelled)
            return;

        if (HasComp<BloodCultDeconvertComponent>(args.User))
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-purifying-blocked-spell"), args.User, args.User, PopupType.SmallCaution);
            args.Cancelled = true;
            return;
        }

        if (_statusEffects.HasStatusEffect(args.User, "Muted"))
            args.Cancelled = true;
    }

    private void OnCultSpellValidate(Entity<BaseCultSpellComponent> spell, ref ActionValidateEvent args)
    {
        if (args.Invalid || spell.Comp.BypassProtection)
            return;

        if (args.Input.EntityTarget is not { } netTarget)
            return;

        var target = GetEntity(netTarget);
        if (!Exists(target) || HasComp<MindShieldComponent>(target))
        {
            args.Invalid = true;
            return;
        }

        var touchEv = new BeforeCastTouchSpellEvent(target);
        RaiseLocalEvent(touchEv);
        if (touchEv.Cancelled)
            args.Invalid = true;
    }

    private void OnSpellShutdown(Entity<BaseCultSpellComponent> spell, ref ComponentShutdown args)
    {
        if (TryComp<ActionComponent>(spell, out var action) &&
            action.AttachedEntity is { } performer &&
            TryComp(performer, out BloodCultSpellsHolderComponent? spellsHolder))
        {
            spellsHolder.SelectedSpells.Remove(spell);
        }
    }

    private void OnComponentStartup(Entity<BloodCultSpellsHolderComponent> cultist, ref ComponentStartup args) =>
        cultist.Comp.MaxSpells = cultist.Comp.DefaultMaxSpells;

    private void OnGetVerbs(Entity<BloodCultSpellsHolderComponent> cultist, ref GetVerbsEvent<ExamineVerb> args)
    {
        if (args.User != args.Target || !args.CanInteract)
            return;

        var addVerb = new ExamineVerb
        {
            Category = VerbCategory.BloodSpells,
            Text = Loc.GetString("blood-cult-select-spells-verb"),
            Priority = 1,
            CloseMenu = true,
            Act = () => SelectBloodSpells(cultist)
        };
        var removeVerb = new ExamineVerb
        {
            Category = VerbCategory.BloodSpells,
            Text = Loc.GetString("blood-cult-remove-spells-verb"),
            Priority = 0,
            CloseMenu = true,
            Act = () => RemoveBloodSpells(cultist)
        };

        args.Verbs.Add(removeVerb);
        args.Verbs.Add(addVerb);
    }

    private void OnSpellSelected(Entity<BloodCultSpellsHolderComponent> cultist, ref RadialSelectorSelectedMessage args)
    {
        if (args.Actor != cultist.Owner
            || !HasComp<BloodCultistComponent>(args.Actor)
            || !_actionBlocker.CanInteract(args.Actor, null))
            return;

        _ui.CloseUi(cultist.Owner, RadialSelectorUiKey.Key, args.Actor);

        if (!cultist.Comp.AddSpellsMode)
        {
            if (EntityUid.TryParse(args.SelectedItem, out var actionUid)
                && cultist.Comp.SelectedSpells.Contains(actionUid))
            {
                _actions.RemoveAction(cultist.Owner, actionUid);
                cultist.Comp.SelectedSpells.Remove(actionUid);
            }

            return;
        }

        if (!cultist.Comp.AvailableSpells.Contains(args.SelectedItem))
            return;

        if (HasComp<BloodCultDeconvertComponent>(args.Actor))
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-purifying-blocked-spell"), args.Actor, args.Actor, PopupType.SmallCaution);
            return;
        }

        if (cultist.Comp.SelectedSpells.Count >= cultist.Comp.MaxSpells)
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-spells-too-many"), cultist, cultist, PopupType.Medium);
            return;
        }

        if (_doAfter.IsRunning(cultist.Comp.DoAfterId))
            return;

        var createSpellEvent = new CreateSpellDoAfterEvent
        {
            ActionProtoId = args.SelectedItem
        };

        var doAfter = new DoAfterArgs(
            EntityManager,
            cultist.Owner,
            cultist.Comp.SpellCreationTime,
            createSpellEvent,
            cultist.Owner)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
            BlockDuplicate = true
        };

        if (_doAfter.TryStartDoAfter(doAfter, out var doAfterId))
            cultist.Comp.DoAfterId = doAfterId;
    }

    private void OnSpellCreated(Entity<BloodCultSpellsHolderComponent> cultist, ref CreateSpellDoAfterEvent args)
    {
        cultist.Comp.DoAfterId = null;
        if (args.Handled || args.Cancelled)
            return;

        if (HasComp<BloodCultDeconvertComponent>(cultist))
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-purifying-blocked-spell"), cultist, cultist, PopupType.SmallCaution);
            return;
        }

        if (cultist.Comp.SelectedSpells.Count >= cultist.Comp.MaxSpells)
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-spells-too-many"), cultist, cultist, PopupType.Medium);
            return;
        }

        var action = _actions.AddAction(cultist, args.ActionProtoId);
        if (action.HasValue)
            cultist.Comp.SelectedSpells.Add(action.Value);
    }

    #endregion

    #region SpellsHandlers

    private void OnSpeakSpell<T>(T ev) where T : BaseActionEvent, IBloodCultSpeakSpell
    {
        if (ev.Handled)
            SpeakSpell(ev.Performer, ev);
    }

    private void OnEmp(BloodCultEmpEvent ev)
    {
        if (ev.Handled)
            return;

        _empSystem.EmpPulse(_transform.GetMapCoordinates(ev.Performer), ev.Range, ev.EnergyConsumption, TimeSpan.FromSeconds(ev.Duration));
        SpeakSpell(ev.Performer, ev);
        ev.Handled = true;
    }

    private void OnSummonEquipment(SummonEquipmentEvent ev)
    {
        if (ev.Handled)
            return;

        var summonedAny = false;
        foreach (var (slot, protoId) in ev.Prototypes)
        {
            var entity = Spawn(protoId, _transform.GetMapCoordinates(ev.Performer));
            if (!_hands.TryPickupAnyHand(ev.Performer, entity) && !ev.Force)
            {
                _popup.PopupEntity(Loc.GetString("blood-cult-spells-no-empty-hand"), ev.Performer, ev.Performer);
                _actions.SetCooldown((ev.Action.Owner, ev.Action.Comp), TimeSpan.FromSeconds(1));
                QueueDel(entity);
                return;
            }

            summonedAny = true;

            if (!TryComp(entity, out ClothingComponent? clothing))
                continue;

            if (_inventory.TryGetSlotEntity(ev.Performer, slot, out _))
                _inventory.TryUnequip(ev.Performer, slot, force: true);

            _inventory.TryEquip(ev.Performer, entity, slot, clothing: clothing, force: true);
        }

        if (summonedAny)
            SpeakSpell(ev.Performer, ev);

        ev.Handled = true;
    }

    private void SpeakSpell(EntityUid performer, IBloodCultSpeakSpell spell)
    {
        if (spell.Speech is not { } speech)
            return;

        _chat.TrySendInGameICMessage(
            performer,
            Loc.GetString(speech),
            spell.ChatType,
            false,
            checkRadioPrefix: false);
    }

    #endregion

    #region Helpers

    private void SelectBloodSpells(Entity<BloodCultSpellsHolderComponent> cultist)
    {
        if (HasComp<BloodCultDeconvertComponent>(cultist))
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-purifying-blocked-spell"), cultist, cultist, PopupType.SmallCaution);
            return;
        }

        if (cultist.Comp.SelectedSpells.Count >= cultist.Comp.MaxSpells)
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-spells-too-many"), cultist, cultist, PopupType.Medium);
            return;
        }

        cultist.Comp.AddSpellsMode = true;

        var radialList = new List<RadialSelectorEntry>();
        foreach (var spellId in cultist.Comp.AvailableSpells)
        {
            var entry = new RadialSelectorEntry
            {
                Prototype = spellId
            };

            radialList.Add(entry);
        }

        var state = new TrackedRadialSelectorState(radialList);

        _ui.SetUiState(cultist.Owner, RadialSelectorUiKey.Key, state);
        _ui.TryToggleUi(cultist.Owner, RadialSelectorUiKey.Key, cultist.Owner);
    }

    private void RemoveBloodSpells(Entity<BloodCultSpellsHolderComponent> cultist)
    {
        if (cultist.Comp.SelectedSpells.Count == 0)
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-no-spells"), cultist, cultist, PopupType.Medium);
            return;
        }

        cultist.Comp.AddSpellsMode = false;

        var radialList = new List<RadialSelectorEntry>();
        foreach (var spell in cultist.Comp.SelectedSpells)
        {
            var entry = new RadialSelectorEntry
            {
                Prototype = spell.ToString(),
                Name = MetaData(spell).EntityName,
                Icon = GetActionIcon(spell)
            };

            radialList.Add(entry);
        }

        var state = new TrackedRadialSelectorState(radialList);

        _ui.SetUiState(cultist.Owner, RadialSelectorUiKey.Key, state);
        _ui.TryToggleUi(cultist.Owner, RadialSelectorUiKey.Key, cultist.Owner);
    }

    private SpriteSpecifier? GetActionIcon(EntityUid actionUid)
    {
        return TryComp(actionUid, out ActionComponent? action) ? action.Icon : null;
    }

    #endregion
}
