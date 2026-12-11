// Based on wwdpublic (White Dream) Blood Cult
using System.Linq;
using Content.Goobstation.Common.Religion;
using Content.Goobstation.Shared.Bible;
using Content.Server._Reserve.GameTicking.Rules;
using Content.Server.Chat.Systems;
using Content.Server.Chemistry.Components;
using Content.Server.DoAfter;
using Content.Server.Fluids.Components;
using Content.Server.Popups;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.Empower;
using Content.Shared._Reserve.Antags.BloodCult.Runes;
using Content.Shared._Reserve.Antags.BloodCult.Runes.Components;
using Content.Shared._Shitmed.Damage;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Chemistry.Components.SolutionManager;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Construction.EntitySystems;
using Content.Shared.Coordinates.Helpers;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.Fluids.Components;
using Content.Shared.Ghost;
using Content.Shared.Interaction;
using Content.Shared.ActionBlocker;
using Content.Shared.Maps;
using Content.Shared.Physics;
using Content.Shared.Popups;
using Content.Shared.Station.Components;
using Content.Shared.UserInterface;
using Robust.Server.Audio;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics.Events;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Reserve.Antags.BloodCult.Runes;

public sealed class BloodCultRuneSystem : SharedBloodCultRuneSystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IPrototypeManager _protoManager = default!;

    [Dependency] private readonly ActionBlockerSystem _actionBlocker = default!;
    [Dependency] private readonly AnchorableSystem _anchorable = default!;
    [Dependency] private readonly AudioSystem _audio = default!;
    [Dependency] private readonly BloodCultRuleSystem _bloodCultRule = default!;
    [Dependency] private readonly ChatSystem _chat = default!;
    [Dependency] private readonly DamageableSystem _damageable = default!;
    [Dependency] private readonly DoAfterSystem _doAfter = default!;
    [Dependency] private readonly EntityLookupSystem _lookup = default!;
    [Dependency] private readonly SharedMapSystem _map = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly SharedSolutionContainerSystem _solutionContainer = default!;
    [Dependency] private readonly TransformSystem _transform = default!;
    [Dependency] private readonly UserInterfaceSystem _userInterface = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CultRuneDrawingComponent, DrawRuneDoAfter>(OnDrawRune);
        SubscribeLocalEvent<CultRuneDrawingComponent, InteractUsingEvent>(OnDrawingInteractUsing);
        SubscribeLocalEvent<CultRuneDrawingComponent, ExaminedEvent>(OnDrawingExamined);

        SubscribeLocalEvent<RuneDrawerComponent, ActivatableUIOpenAttemptEvent>(OnAttemptOpenUi);
        SubscribeLocalEvent<RuneDrawerComponent, BeforeActivatableUIOpenEvent>(BeforeOpenUi);
        SubscribeLocalEvent<RuneDrawerComponent, RuneDrawerSelectedMessage>(OnRuneSelected);

        SubscribeLocalEvent<BloodCultRuneComponent, ActivateInWorldEvent>(OnRuneActivate);
        SubscribeLocalEvent<BloodCultRuneComponent, InteractUsingEvent>(OnRuneInteractUsing);
        SubscribeLocalEvent<BloodCultRuneComponent, RuneEraseDoAfterEvent>(OnRuneErase);
        SubscribeLocalEvent<BloodCultRuneComponent, StartCollideEvent>(OnRuneCollide);
    }

    private void OnAttemptOpenUi(Entity<RuneDrawerComponent> ent, ref ActivatableUIOpenAttemptEvent args)
    {
        if (!HasComp<BloodCultDeconvertComponent>(args.User))
            return;

        _popup.PopupEntity(Loc.GetString("blood-cult-purifying-blocked-rune"), args.User, args.User, PopupType.SmallCaution);
        args.Cancel();
    }

    private void BeforeOpenUi(Entity<RuneDrawerComponent> ent, ref BeforeActivatableUIOpenEvent args)
    {
        var availableRunes = new List<ProtoId<BloodCultRunePrototype>>();
        var runeSelectorArray = _protoManager.EnumeratePrototypes<BloodCultRunePrototype>().OrderBy(r => r.ID).ToArray();

        foreach (var runeSelector in runeSelectorArray)
        {
            if (runeSelector.RequireTargetDead && !_bloodCultRule.IsObjectiveFinished() ||
                runeSelector.RequiredTotalCultists > _bloodCultRule.GetTotalCultists())
                continue;

            availableRunes.Add(runeSelector.ID);
        }

        _userInterface.SetUiState(ent.Owner, RuneDrawerBuiKey.Key, new RuneDrawerMenuState(availableRunes));
    }

    private void OnRuneSelected(Entity<RuneDrawerComponent> ent, ref RuneDrawerSelectedMessage args)
    {
        if (!_protoManager.TryIndex(args.SelectedRune, out var runeSelector)
            || EntityWhitelist.IsWhitelistFail(ent.Comp.Whitelist, args.Actor)
            || !_actionBlocker.CanInteract(args.Actor, ent))
            return;

        if (HasComp<BloodCultDeconvertComponent>(args.Actor))
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-purifying-blocked-rune"), args.Actor, args.Actor, PopupType.SmallCaution);
            return;
        }

        if (!CanDrawRuneAt(args.Actor, runeSelector))
            return;

        if (runeSelector.RequiredTotalCultists > _bloodCultRule.GetTotalCultists())
            return;

        if (runeSelector.RequireTargetDead)
        {
            if (!_bloodCultRule.IsObjectiveFinished())
            {
                _popup.PopupEntity(Loc.GetString("blood-cult-rune-rending-target-alive"), args.Actor, args.Actor);
                return;
            }

            if (!_bloodCultRule.CanDrawRendingRune(args.Actor))
            {
                _popup.PopupEntity(Loc.GetString("blood-cult-rune-cant-draw-rending"), args.Actor, args.Actor);
                return;
            }
        }

        var timeToDraw = runeSelector.DrawTime;
        if (TryComp(args.Actor, out BloodCultEmpoweredComponent? empowered))
            timeToDraw *= empowered.RuneTimeMultiplier;

        DealDamage(args.Actor, runeSelector.DrawDamage);
        _audio.PlayPredicted(ent.Comp.StartDrawingSound, ent, args.Actor, AudioParams.Default.WithMaxDistance(2f));

        var pos = _transform.GetMoverCoordinates(args.Actor).SnapToGrid(EntityManager);
        var unfinished = SpawnAtPosition(runeSelector.Unfinished, pos);
        var drawing = Comp<CultRuneDrawingComponent>(unfinished);
        drawing.Rune = args.SelectedRune;
        drawing.TimeRemaining = TimeSpan.FromSeconds(timeToDraw);
        drawing.EndDrawingSound = ent.Comp.EndDrawingSound;
        Dirty(unfinished, drawing);

        _popup.PopupEntity(Loc.GetString("blood-cult-rune-unfinished-placed"), unfinished, args.Actor);
    }

    private bool CanDrawRuneAt(EntityUid user, BloodCultRunePrototype runeSelector)
    {
        var xform = Transform(user);
        if (xform.GridUid is not { } gridUid
            || !HasComp<StationMemberComponent>(gridUid)
            || !TryComp<MapGridComponent>(gridUid, out var grid))
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-rune-cant-draw"), user, user);
            return false;
        }

        var snapped = _transform.GetMoverCoordinates(user).SnapToGrid(EntityManager);
        var radius = Math.Max(0.4f, runeSelector.Size * 0.45f);
        foreach (var existing in _lookup.GetEntitiesInRange(snapped, radius))
        {
            if (HasComp<BloodCultRuneComponent>(existing) || HasComp<CultRuneDrawingComponent>(existing))
            {
                _popup.PopupEntity(Loc.GetString("blood-cult-rune-area-not-free"), user, user);
                return false;
            }
        }

        var gridEnt = new Entity<MapGridComponent>(gridUid, grid);
        var tile = _map.GetTileRef(gridEnt, snapped);
        if (tile == TileRef.Zero)
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-rune-cant-draw"), user, user);
            return false;
        }

        var max = runeSelector.Size / 2;
        var min = -max;
        for (var y = min; y <= max; y++)
        {
            for (var x = min; x <= max; x++)
            {
                var pos = tile.GridIndices + new Vector2i(x, y);
                if (!_anchorable.TileFree(grid, pos, (int) CollisionGroup.WallLayer))
                {
                    _popup.PopupEntity(Loc.GetString("blood-cult-rune-area-blocked"), user, user);
                    return false;
                }
            }
        }

        return true;
    }

    private void OnDrawingInteractUsing(Entity<CultRuneDrawingComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled)
            return;

        if (TryComp<BibleComponent>(args.Used, out var bible) && HasComp<BibleUserComponent>(args.User))
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-rune-erased"), ent, args.User);
            _audio.PlayPvs(bible.HealSoundPath, args.User);
            QueueDel(ent);
            args.Handled = true;
            return;
        }

        if (!TryComp(args.Used, out RuneDrawerComponent? runeDrawer))
            return;

        if (HasComp<BloodCultDeconvertComponent>(args.User))
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-purifying-blocked-rune"), args.User, args.User, PopupType.SmallCaution);
            args.Handled = true;
            return;
        }

        if (ent.Comp.Rune is not { } runeId || !_protoManager.TryIndex(runeId, out var runeSelector))
            return;

        if (EntityWhitelist.IsWhitelistFail(runeDrawer.Whitelist, args.User))
            return;

        if (runeSelector.RequireTargetDead)
        {
            if (!_bloodCultRule.IsObjectiveFinished())
            {
                _popup.PopupEntity(Loc.GetString("blood-cult-rune-rending-target-alive"), ent, args.User);
                args.Handled = true;
                return;
            }

            if (!_bloodCultRule.CanDrawRendingRune(args.User))
            {
                _popup.PopupEntity(Loc.GetString("blood-cult-rune-cant-draw-rending"), ent, args.User);
                args.Handled = true;
                return;
            }
        }

        if (_doAfter.IsRunning(ent.Comp.ActiveDoAfter))
            return;

        var ev = new DrawRuneDoAfter
        {
            Rune = runeId,
            EndDrawingSound = ent.Comp.EndDrawingSound
        };

        var argsDoAfterEvent = new DoAfterArgs(EntityManager, args.User, ent.Comp.TimeRemaining, ev, ent, ent, used: args.Used)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true
        };

        if (!_doAfter.TryStartDoAfter(argsDoAfterEvent, out ent.Comp.ActiveDoAfter))
            return;

        ent.Comp.StartedDrawing = _timing.CurTime;
        Dirty(ent);
        _popup.PopupEntity(Loc.GetString("blood-cult-rune-started-carving"), ent, args.User);
        args.Handled = true;
    }

    private void OnDrawRune(Entity<CultRuneDrawingComponent> ent, ref DrawRuneDoAfter args)
    {
        ent.Comp.ActiveDoAfter = null;

        if (args.Cancelled || HasComp<BloodCultDeconvertComponent>(args.User))
        {
            if (HasComp<BloodCultDeconvertComponent>(args.User))
                _popup.PopupEntity(Loc.GetString("blood-cult-purifying-blocked-rune"), args.User, args.User, PopupType.SmallCaution);

            var spent = _timing.CurTime - ent.Comp.StartedDrawing;
            if (spent > TimeSpan.Zero)
            {
                var remaining = Math.Max(0.1, (ent.Comp.TimeRemaining - spent * 0.5).TotalSeconds);
                ent.Comp.TimeRemaining = TimeSpan.FromSeconds(remaining);
                Dirty(ent);
            }

            return;
        }

        if (!_protoManager.TryIndex(args.Rune, out var runeSelector))
            return;

        if (_protoManager.TryIndex(runeSelector.Prototype, out var runeProto)
            && runeProto.TryGetComponent<BloodCultRuneComponent>(out var runeProtoComp)
            && runeProtoComp.TriggerRendingMarkers
            && !_bloodCultRule.TryConsumeNearestMarker(args.User))
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-rune-cant-draw-rending"), args.User, args.User);
            return;
        }

        _audio.PlayPvs(args.EndDrawingSound, ent, AudioParams.Default.WithMaxDistance(2f));
        var runeEnt = SpawnAtPosition(runeSelector.Prototype, Transform(ent).Coordinates);
        QueueDel(ent);

        var ev = new AfterRunePlaced(args.User);
        RaiseLocalEvent(runeEnt, ev);
    }

    private void OnDrawingExamined(Entity<CultRuneDrawingComponent> ent, ref ExaminedEvent args)
    {
        if (ent.Comp.Rune is not { } runeId
            || !_protoManager.TryIndex(runeId, out var runeSelector)
            || !_protoManager.TryIndex(runeSelector.Prototype, out var runeProto))
            return;

        if (!HasComp<BloodCultistComponent>(args.Examiner) && !HasComp<GhostComponent>(args.Examiner))
            return;

        args.PushMarkup(Loc.GetString("blood-cult-rune-unfinished-examine", ("rune", runeProto.Name)));
    }

    private void OnRuneActivate(Entity<BloodCultRuneComponent> rune, ref ActivateInWorldEvent args)
    {
        if (!HasComp<BloodCultistComponent>(args.User))
            return;

        if (HasComp<BloodCultDeconvertComponent>(args.User))
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-purifying-blocked-rune"), args.User, args.User, PopupType.SmallCaution);
            return;
        }

        var cultists = GatherCultists(rune, rune.Comp.RuneActivationRange);
        if (cultists.Count < rune.Comp.RequiredInvokers)
            return;

        var invokeRuneEvent = new InvokeRuneEvent(args.User, cultists);
        RaiseLocalEvent(rune, invokeRuneEvent);
        if (invokeRuneEvent.Cancelled)
            return;

        foreach (var cultist in cultists)
        {
            DealDamage(cultist, rune.Comp.ActivationDamage);

            if (!string.IsNullOrEmpty(rune.Comp.InvokePhrase))
            {
                _chat.TrySendInGameICMessage(
                    cultist,
                    rune.Comp.InvokePhrase,
                    rune.Comp.InvokeChatType,
                    false,
                    checkRadioPrefix: false);
            }
        }

        args.Handled = true;
        var afterInvokeRuneEvent = new AfterInvokeRuneEvent(args.User);
        RaiseLocalEvent(rune, afterInvokeRuneEvent);
    }

    private void OnRuneInteractUsing(Entity<BloodCultRuneComponent> rune, ref InteractUsingEvent args)
    {
        if (!rune.Comp.CanBeErased)
            return;

        if (TryComp<BibleComponent>(args.Used, out var bible) && HasComp<BibleUserComponent>(args.User))
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-rune-erased"), rune, args.User);
            _audio.PlayPvs(bible.HealSoundPath, args.User);
            QueueDel(args.Target);
            args.Handled = true;
            return;
        }

        if (!TryComp(args.Used, out RuneDrawerComponent? runeDrawer))
            return;

        var argsDoAfterEvent =
            new DoAfterArgs(EntityManager, args.User, runeDrawer.EraseTime, new RuneEraseDoAfterEvent(), rune, target: rune, used: args.Used)
            {
                BreakOnMove = true,
                BreakOnDamage = true,
                NeedHand = true
            };

        if (_doAfter.TryStartDoAfter(argsDoAfterEvent))
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-rune-started-erasing"), rune, args.User);
            args.Handled = true;
        }
    }

    private void OnRuneErase(Entity<BloodCultRuneComponent> ent, ref RuneEraseDoAfterEvent args)
    {
        if (args.Cancelled)
            return;

        _popup.PopupEntity(Loc.GetString("blood-cult-rune-erased"), ent, args.User);
        QueueDel(ent);
    }

    private void OnRuneCollide(Entity<BloodCultRuneComponent> rune, ref StartCollideEvent args)
    {
        if (!rune.Comp.CanBeErased ||
            !TryComp<SolutionContainerManagerComponent>(args.OtherEntity, out var solutionContainer) ||
            !HasComp<VaporComponent>(args.OtherEntity) && !HasComp<SprayComponent>(args.OtherEntity))
            return;

        if (_solutionContainer.EnumerateSolutions((args.OtherEntity, solutionContainer))
            .Any(solution => solution.Solution.Comp.Solution.ContainsPrototype(rune.Comp.HolyWaterPrototype)))
            QueueDel(rune);
    }

    private void DealDamage(EntityUid user, DamageSpecifier? damage = null)
    {
        if (damage is null)
            return;

        // So the original DamageSpecifier will not be changed.
        var newDamage = new DamageSpecifier(damage);
        if (TryComp(user, out BloodCultEmpoweredComponent? empowered))
        {
            foreach (var (key, value) in damage.DamageDict)
                newDamage.DamageDict[key] = value * empowered.RuneDamageMultiplier;
        }

        _damageable.TryChangeDamage(
            user,
            newDamage,
            true,
            targetPart: TargetBodyPart.All,
            ignoreBlockers: true,
            splitDamage: SplitDamageBehavior.SplitEnsureAll);
    }
}
