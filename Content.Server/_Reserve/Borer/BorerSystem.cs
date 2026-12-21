using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Content.Goobstation.Shared.Changeling.Components;
using Content.Server.Administration;
using Content.Server.Administration.Logs;
using Content.Server.Body.Systems;
using Content.Server.Damage.Systems;
using Content.Server.Medical;
using Content.Server.Mind;
using Content.Server.Popups;
using Content.Shared.Actions;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Chemistry;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Damage.Components;
using Content.Shared.Database;
using Content.Shared.DoAfter;
using Content.Shared.FixedPoint;
using Content.Shared.Humanoid;
using Content.Shared.Interaction;
using Content.Shared.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared._Reserve.Borer;
using Content.Shared.Silicons.Borgs.Components;
using Content.Shared.Stunnable;
using Robust.Server.GameObjects;
using Robust.Shared.Containers;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Reserve.Borer;

public sealed class BorerSystem : EntitySystem
{
    [Dependency] private readonly SharedActionsSystem _actions = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfter = default!;
    [Dependency] private readonly SharedContainerSystem _containers = default!;
    [Dependency] private readonly SharedMindSystem _minds = default!;
    [Dependency] private readonly SharedBloodstreamSystem _blood = default!;
    [Dependency] private readonly SharedSolutionContainerSystem _solutions = default!;
    [Dependency] private readonly ReactiveSystem _reactive = default!;
    [Dependency] private readonly SharedStunSystem _stun = default!;
    [Dependency] private readonly BodySystem _body = default!;
    [Dependency] private readonly VomitSystem _vomit = default!;
    [Dependency] private readonly GodmodeSystem _godmode = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly QuickDialogSystem _dialog = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;
    [Dependency] private readonly SharedInteractionSystem _interaction = default!;
    [Dependency] private readonly IPrototypeManager _protos = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IAdminLogManager _adminLog = default!;

    private const string InfestAction = "ActionBorerInfest";
    private const string StunAction = "ActionBorerStunVictim";
    private const string LeaveAction = "ActionBorerOut";
    private const string SpeakAction = "ActionBorerBrainSpeech";
    private const string InjectAction = "ActionBorerInjectWindowOpen";
    private const string ScanAction = "ActionBorerScan";
    private const string TakeAction = "ActionBorerBrainTake";
    private const string ResistAction = "ActionBorerBrainResist";
    private const string ReleaseAction = "ActionBorerBrainRelease";
    private const string ReproduceAction = "ActionBorerReproduce";

    public override void Initialize()
    {
        SubscribeLocalEvent<ReserveBorerComponent, MapInitEvent>(OnInit);
        SubscribeLocalEvent<ReserveBorerComponent, BorerInfestActionEvent>(OnInfest);
        SubscribeLocalEvent<ReserveBorerComponent, BorerInfestDoAfterEvent>(OnInfestFinished);
        SubscribeLocalEvent<ReserveBorerComponent, BorerStunActionEvent>(OnStun);
        SubscribeLocalEvent<ReserveBorerComponent, BorerLeaveActionEvent>(OnLeave);
        SubscribeLocalEvent<ReserveBorerComponent, BorerSpeakActionEvent>(OnSpeak);
        SubscribeLocalEvent<ReserveBorerComponent, BorerInjectMenuActionEvent>(OnInjectMenu);
        SubscribeLocalEvent<ReserveBorerComponent, BorerScanActionEvent>(OnScan);
        SubscribeLocalEvent<ReserveBorerComponent, BorerInjectMessage>(OnInject);
        SubscribeLocalEvent<ReserveBorerComponent, BorerTakeActionEvent>(OnTake);
        SubscribeLocalEvent<ReserveBorerComponent, BorerTakeDoAfterEvent>(OnTakeFinished);
        SubscribeLocalEvent<ReserveBorerComponent, BorerResistActionEvent>(OnResist);
        SubscribeLocalEvent<ReserveBorerComponent, BorerResistDoAfterEvent>(OnResistFinished);
        SubscribeLocalEvent<ReserveBorerComponent, EntityTerminatingEvent>(OnWormTerminating, before: new[] { typeof(MindSystem) });
        SubscribeLocalEvent<BorerHostComponent, BorerInjectMenuActionEvent>(OnHostInjectMenu);
        SubscribeLocalEvent<BorerHostComponent, BorerInjectMessage>(OnHostInject);
        SubscribeLocalEvent<BorerHostComponent, BorerReleaseActionEvent>(OnRelease);
        SubscribeLocalEvent<BorerHostComponent, BorerReproduceActionEvent>(OnReproduce);
        SubscribeLocalEvent<BorerHostComponent, BorerReproduceDoAfterEvent>(OnReproduceFinished);
        SubscribeLocalEvent<BorerHostComponent, MobStateChangedEvent>(OnHostStateChanged);
        SubscribeLocalEvent<BorerHostComponent, EntityTerminatingEvent>(OnHostTerminating, before: new[] { typeof(MindSystem) });
    }

    private void OnInit(EntityUid uid, ReserveBorerComponent comp, MapInitEvent args)
    {
        var link = EnsureComp<BorerLinkComponent>(uid);
        SetWormActions(uid, link, InfestAction, StunAction);
    }

    private void SetWormActions(EntityUid uid, BorerLinkComponent link, params string[] prototypes)
    {
        ClearActions(uid, link.WormActions);
        foreach (var prototype in prototypes)
        {
            if (_actions.AddAction(uid, prototype) is {} action)
                link.WormActions.Add(action);
        }
    }

    private void ClearActions(EntityUid uid, List<EntityUid> actions)
    {
        foreach (var action in actions)
        {
            _actions.RemoveAction(uid, action);
            QueueDel(action);
        }
        actions.Clear();
    }

    private void SetInfestedActions(EntityUid uid, BorerLinkComponent link) =>
        SetWormActions(uid, link, LeaveAction, SpeakAction, InjectAction, ScanAction, TakeAction);

    private bool CanInfest(EntityUid target, ReserveBorerComponent comp) =>
        !TerminatingOrDeleted(target) && HasComp<HumanoidAppearanceComponent>(target)
        && HasComp<BloodstreamComponent>(target)
        && !HasComp<BorerHostComponent>(target)
        && !HasComp<ChangelingComponent>(target) && !HasComp<BorgChassisComponent>(target)
        && TryComp<MobStateComponent>(target, out var state) && state.CurrentState != MobState.Dead
        && _body.GetBodyOrganEntityComps<BrainComponent>(target).Count != 0
        && Sugar(target) <= comp.InfestSugarLimit;

    private FixedPoint2 Sugar(EntityUid host)
    {
        if (!_solutions.TryGetSolution(host, BloodstreamComponent.DefaultBloodSolutionName, out _, out var solution))
            return FixedPoint2.Zero;
        return solution.Contents.Where(r => r.Reagent.Prototype == "Sugar")
            .Aggregate(FixedPoint2.Zero, (sum, r) => sum + r.Quantity);
    }

    private void OnInfest(EntityUid uid, ReserveBorerComponent comp, BorerInfestActionEvent args)
    {
        if (args.Handled || comp.Infested || !_interaction.InRangeUnobstructed(uid, args.Target, comp.InfestRange))
            return;
        if (!CanInfest(args.Target, comp))
        {
            var reason = HasComp<BorerHostComponent>(args.Target) ? "borer-popup-infest-occupied"
                : Sugar(args.Target) > comp.InfestSugarLimit ? "borer-popup-infest-sugar" : "borer-popup-infest-failed";
            _popup.PopupEntity(Loc.GetString(reason), uid, uid);
            return;
        }
        args.Handled = _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, uid, TimeSpan.FromSeconds(comp.InfestSeconds),
            new BorerInfestDoAfterEvent(), uid, target: args.Target)
            { BreakOnMove = true, BreakOnDamage = true, DistanceThreshold = comp.InfestRange, Hidden = true });
        if (args.Handled)
            _popup.PopupEntity(Loc.GetString("borer-popup-infest-warning"), args.Target, args.Target);
    }

    private void OnInfestFinished(EntityUid uid, ReserveBorerComponent comp, BorerInfestDoAfterEvent args)
    {
        if (!args.Cancelled && !args.Handled && args.Target is {} target)
            args.Handled = TryInfest(uid, target);
    }

    public bool TryInfest(EntityUid uid, EntityUid target)
    {
        if (!TryComp<ReserveBorerComponent>(uid, out var comp) || comp.Infested
            || !CanInfest(target, comp) || !_interaction.InRangeUnobstructed(uid, target, comp.InfestRange))
            return false;

        var link = EnsureComp<BorerLinkComponent>(uid);
        var host = AddComp<BorerHostComponent>(target);
        host.Worm = uid;
        host.Container = _containers.EnsureContainer<ContainerSlot>(target, "ReserveBorer");
        if (!_containers.Insert(uid, host.Container))
        {
            RemComp<BorerHostComponent>(target);
            return false;
        }
        link.Host = target;
        link.NextPoint = _timing.CurTime + TimeSpan.FromSeconds(comp.PointIntervalSeconds);
        comp.Infested = true;
        link.AddedGodmode = !HasComp<GodmodeComponent>(uid);
        if (link.AddedGodmode)
            _godmode.EnableGodmode(uid);
        SetInfestedActions(uid, link);
        Dirty(uid, comp);
        return true;
    }

    private void OnStun(EntityUid uid, ReserveBorerComponent comp, BorerStunActionEvent args)
    {
        if (args.Handled || comp.Infested || !_interaction.InRangeUnobstructed(uid, args.Target, comp.InfestRange))
            return;
        TimeSpan? duration = TimeSpan.FromSeconds(comp.ParalyzeSeconds);
        var autoStand = true;
        var drop = true;
        args.Handled = true;
        if (_stun.CanKnockdown(args.Target, ref duration, ref autoStand, ref drop)
            && _stun.TryKnockdown(args.Target, TimeSpan.FromSeconds(comp.ParalyzeSeconds), autoStand: autoStand, drop: drop))
            _stun.TryUpdateStunDuration(args.Target, duration);
    }

    private void OnLeave(EntityUid uid, ReserveBorerComponent comp, BorerLeaveActionEvent args)
    {
        if (!args.Handled && comp.Infested && !comp.Controlling)
            args.Handled = TryLeave(uid);
    }

    public bool TryLeave(EntityUid uid, bool hostTerminating = false, bool wormTerminating = false)
    {
        if (!TryComp<ReserveBorerComponent>(uid, out var comp)
            || !TryComp<BorerLinkComponent>(uid, out var link)
            || link.Host is not {} host || link.Exiting)
            return false;
        link.Exiting = true;
        RestoreControl(uid, comp, link, hostTerminating, wormTerminating);
        if (TryComp<BorerHostComponent>(host, out var hostComp) && hostComp.Worm == uid)
        {
            if (hostComp.Container.Contains(uid))
                _containers.Remove(uid, hostComp.Container, reparent: !wormTerminating, force: true);
            if (!hostTerminating)
                RemComp<BorerHostComponent>(host);
        }
        if (!hostTerminating)
            _vomit.Vomit(host, -comp.LeaveVomitPenalty, -comp.LeaveVomitPenalty);
        link.Host = null;
        comp.Infested = false;
        if (link.AddedGodmode && !wormTerminating)
            _godmode.DisableGodmode(uid);
        if (!wormTerminating)
        {
            _ui.CloseUi(uid, BorerUiKey.Key, uid);
            SetWormActions(uid, link, InfestAction, StunAction);
            foreach (var action in link.WormActions)
                _actions.SetCooldown(action, TimeSpan.FromSeconds(comp.LeaveCooldownSeconds));
            Dirty(uid, comp);
        }
        link.Exiting = false;
        return true;
    }

    private bool CanControl(ReserveBorerComponent comp, BorerLinkComponent link) =>
        comp.Infested && !comp.Controlling && comp.Points >= comp.ControlCost
        && link.Host is {} host && !TerminatingOrDeleted(host)
        && TryComp<MobStateComponent>(host, out var state) && state.CurrentState == MobState.Alive
        && Sugar(host) <= comp.ControlSugarLimit;

    private void OnTake(EntityUid uid, ReserveBorerComponent comp, BorerTakeActionEvent args)
    {
        if (args.Handled || !TryComp<BorerLinkComponent>(uid, out var link) || link.Host is not {} host)
            return;
        if (!CanControl(comp, link))
        {
            var reason = comp.Points < comp.ControlCost ? "borer-popup-lowchem"
                : Sugar(host) > comp.ControlSugarLimit ? "borer-popup-toomuchsugar" : "borer-popup-braintake-critical";
            _popup.PopupEntity(Loc.GetString(reason), uid, uid);
            return;
        }
        args.Handled = _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, uid, TimeSpan.FromSeconds(comp.ControlSeconds),
            new BorerTakeDoAfterEvent(), uid) { Hidden = true });
    }

    private void OnTakeFinished(EntityUid uid, ReserveBorerComponent comp, BorerTakeDoAfterEvent args)
    {
        if (!args.Cancelled && !args.Handled)
            args.Handled = TryTakeControl(uid);
    }

    // Detach both minds before attaching either one; the normal TransferTo API must not
    // ghost a mind simply because its destination is still occupied by the other player.
    public bool TryTakeControl(EntityUid uid)
    {
        if (!TryComp<ReserveBorerComponent>(uid, out var comp)
            || !TryComp<BorerLinkComponent>(uid, out var link) || !CanControl(comp, link)
            || link.Host is not {} host || !_minds.TryGetMind(uid, out var wormMind, out var _))
            return false;

        var hasHostMind = _minds.TryGetMind(host, out var hostMind, out var _);
        if (hasHostMind && hostMind == wormMind)
            return false;
        link.WormMind = wormMind;
        link.HostMind = hasHostMind ? hostMind : null;
        _ui.CloseUi(uid, BorerUiKey.Key, uid);
        _minds.TransferTo(wormMind, null, ghostCheckOverride: true, createGhost: false);
        if (hasHostMind)
            _minds.TransferTo(hostMind, null, ghostCheckOverride: true, createGhost: false);
        _minds.TransferTo(wormMind, host, ghostCheckOverride: true);
        if (hasHostMind)
            _minds.TransferTo(hostMind, uid, ghostCheckOverride: true);
        comp.Points -= comp.ControlCost;
        comp.Controlling = true;
        SetWormActions(uid, link, ResistAction, SpeakAction);
        foreach (var proto in new[] { ReleaseAction, ReproduceAction, InjectAction })
            if (_actions.AddAction(host, proto) is {} action)
                link.HostActions.Add(action);
        Dirty(uid, comp);
        _popup.PopupEntity(Loc.GetString("borer-popup-braintake-success"), host, host);
        if (hasHostMind)
            _popup.PopupEntity(Loc.GetString("borer-popup-braintake-alert"), uid, uid);
        return true;
    }

    public void RestoreControl(EntityUid uid, ReserveBorerComponent comp, BorerLinkComponent link,
        bool hostTerminating = false, bool wormTerminating = false)
    {
        if (!comp.Controlling || link.Host is not {} host)
            return;

        var wormPresent = link.WormMind is {} wormMind && _minds.TryGetMind(host, out var currentWorm, out _) && currentWorm == wormMind;
        var hostPresent = link.HostMind is {} hostMind && _minds.TryGetMind(uid, out var currentHost, out _) && currentHost == hostMind;
        comp.Controlling = false;
        // The returning host must not inherit the parasite's open reagent menu.
        if (!hostTerminating)
        {
            _ui.CloseUi(host, BorerUiKey.Key);
            _ui.SetUiState(host, BorerUiKey.Key, null);
        }
        var wormDestination = !wormTerminating && (hostPresent || !_minds.TryGetMind(uid, out _, out _));
        var hostDestination = !hostTerminating && (wormPresent || !_minds.TryGetMind(host, out _, out _));
        if (wormPresent)
            _minds.TransferTo(link.WormMind!.Value, null, ghostCheckOverride: true, createGhost: !wormDestination);
        if (hostPresent)
            _minds.TransferTo(link.HostMind!.Value, null, ghostCheckOverride: true, createGhost: !hostDestination);
        if (wormPresent && wormDestination)
            _minds.TransferTo(link.WormMind!.Value, uid, ghostCheckOverride: true);
        if (hostPresent && hostDestination)
            _minds.TransferTo(link.HostMind!.Value, host, ghostCheckOverride: true);
        link.WormMind = null;
        link.HostMind = null;
        ClearActions(host, link.HostActions);
        if (!wormTerminating && !link.Exiting)
            SetInfestedActions(uid, link);
        if (!wormTerminating)
            Dirty(uid, comp);
    }

    private void OnResist(EntityUid uid, ReserveBorerComponent comp, BorerResistActionEvent args)
    {
        if (!args.Handled && comp.Controlling)
            args.Handled = _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, uid, TimeSpan.FromSeconds(comp.ResistSeconds),
                new BorerResistDoAfterEvent(), uid) { Hidden = true });
    }

    private void OnResistFinished(EntityUid uid, ReserveBorerComponent comp, BorerResistDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || !TryComp<BorerLinkComponent>(uid, out var link))
            return;
        RestoreControl(uid, comp, link);
        args.Handled = true;
    }

    private void OnRelease(EntityUid uid, BorerHostComponent host, BorerReleaseActionEvent args)
    {
        if (args.Handled || !TryComp<ReserveBorerComponent>(host.Worm, out var comp)
            || !TryComp<BorerLinkComponent>(host.Worm, out var link))
            return;
        RestoreControl(host.Worm, comp, link);
        args.Handled = true;
    }

    private void OnReproduce(EntityUid uid, BorerHostComponent host, BorerReproduceActionEvent args)
    {
        if (args.Handled || !TryComp<ReserveBorerComponent>(host.Worm, out var comp)
            || !comp.Controlling || comp.Points < comp.ReproduceCost)
            return;
        args.Handled = _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, uid, TimeSpan.FromSeconds(comp.ReproduceSeconds),
            new BorerReproduceDoAfterEvent(), uid) { Hidden = true });
    }

    private void OnReproduceFinished(EntityUid uid, BorerHostComponent host, BorerReproduceDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || !TryComp<ReserveBorerComponent>(host.Worm, out var comp)
            || !comp.Controlling || comp.Points < comp.ReproduceCost)
            return;
        comp.Points -= comp.ReproduceCost;
        Dirty(host.Worm, comp);
        _vomit.Vomit(uid, -comp.ReproduceVomitPenalty, -comp.ReproduceVomitPenalty);
        Spawn(comp.Offspring, Transform(uid).Coordinates);
        args.Handled = true;
    }

    private void OnSpeak(EntityUid uid, ReserveBorerComponent comp, BorerSpeakActionEvent args)
    {
        if (args.Handled || !TryComp<BorerLinkComponent>(uid, out var link) || link.Host is not {} host
            || !TryComp<ActorComponent>(uid, out var actor))
            return;
        _dialog.OpenDialog(actor.PlayerSession, Loc.GetString("borer-ui-converse-title"),
            Loc.GetString("borer-ui-converse-message"), (string message) =>
            {
                if (TerminatingOrDeleted(uid) || TerminatingOrDeleted(host)
                    || link.Host != host || !TryComp<ActorComponent>(uid, out var current)
                    || current.PlayerSession != actor.PlayerSession)
                    return;
                message = message.Trim();
                if (message.Length == 0)
                    return;
                if (message.Length > 256)
                    message = message[..256];
                _popup.PopupEntity(message, uid, uid);
                _popup.PopupEntity(message, host, host);
                _adminLog.Add(LogType.Chat, LogImpact.Medium,
                    $"Borer telepathy from {ToPrettyString(uid):player} to {ToPrettyString(host):player}: {message}");
            });
        args.Handled = true;
    }

    private void OnInjectMenu(EntityUid uid, ReserveBorerComponent comp, BorerInjectMenuActionEvent args)
    {
        if (!args.Handled)
            args.Handled = TryOpenInjectionMenu(uid);
    }

    private void OnHostInjectMenu(EntityUid uid, BorerHostComponent comp, BorerInjectMenuActionEvent args)
    {
        if (!args.Handled)
            args.Handled = TryOpenInjectionMenu(uid);
    }

    // Resolve the parasite from the acting body, not from client-supplied data.
    // During possession only the parasite's mind in the host can spend chemicals.
    private bool TryGetInjectionSource(EntityUid actor, out EntityUid worm,
        [NotNullWhen(true)] out ReserveBorerComponent? comp, out EntityUid host)
    {
        worm = TryComp<BorerHostComponent>(actor, out var possessed) ? possessed.Worm : actor;
        comp = null;
        host = default;
        if (TerminatingOrDeleted(actor) || TerminatingOrDeleted(worm)
            || !TryComp(worm, out comp) || !comp.Infested
            || !TryComp<BorerLinkComponent>(worm, out var link) || link.Exiting
            || link.Host is not {} target || TerminatingOrDeleted(target)
            || !TryComp<BorerHostComponent>(target, out var hostComp) || hostComp.Worm != worm)
            return false;

        host = target;
        if (!comp.Controlling)
            return actor == worm;

        return actor == host && link.WormMind is {} expected
            && _minds.TryGetMind(actor, out var current, out _) && current == expected;
    }

    private bool TryOpenInjectionMenu(EntityUid actor)
    {
        if (!TryGetInjectionSource(actor, out var worm, out var comp, out var host))
            return false;

        // Bind to the body controlled by the parasite; no access to the contained worm is needed.
        if (actor != worm && !_ui.HasUi(actor, BorerUiKey.Key))
            _ui.SetUi(actor, BorerUiKey.Key, new InterfaceData("BorerBoundUserInterface"));
        return OpenMenu(actor, comp, host, false);
    }

    private void OnScan(EntityUid uid, ReserveBorerComponent comp, BorerScanActionEvent args)
    {
        if (!args.Handled && TryGetInjectionSource(uid, out _, out var source, out var host))
            args.Handled = OpenMenu(uid, source, host, true);
    }

    private bool OpenMenu(EntityUid uid, ReserveBorerComponent comp, EntityUid host, bool scan)
    {
        var blood = new Dictionary<string, FixedPoint2>();
        if (scan && _solutions.TryGetSolution(host, BloodstreamComponent.DefaultBloodSolutionName, out _, out var solution))
            foreach (var reagent in solution.Contents)
                blood[reagent.Reagent.Prototype] = blood.GetValueOrDefault(reagent.Reagent.Prototype) + reagent.Quantity;
        var reagents = comp.ReagentCosts.ToDictionary(kv => kv.Key.Id, kv => kv.Value);
        _ui.SetUiState(uid, BorerUiKey.Key, new BorerUiState(scan, comp.Points, comp.InjectionAmount, reagents, blood));
        return _ui.TryOpenUi(uid, BorerUiKey.Key, uid);
    }

    private void OnInject(EntityUid uid, ReserveBorerComponent comp, BorerInjectMessage args) =>
        HandleInjectionMessage(uid, args);

    private void OnHostInject(EntityUid uid, BorerHostComponent comp, BorerInjectMessage args) =>
        HandleInjectionMessage(uid, args);

    private void HandleInjectionMessage(EntityUid uid, BorerInjectMessage args)
    {
        if (args.Actor != uid || !Equals(args.UiKey, BorerUiKey.Key)
            || !_ui.IsUiOpen(uid, BorerUiKey.Key, uid) || !TryInject(uid, args.Reagent))
            return;
        TryOpenInjectionMenu(uid);
    }

    public bool TryInject(EntityUid actor, string reagent)
    {
        if (!TryGetInjectionSource(actor, out var worm, out var comp, out var host)
            || !comp.ReagentCosts.TryGetValue(reagent, out var cost)
            || comp.Points < cost || !_protos.TryIndex<ReagentPrototype>(reagent, out _))
            return false;
        var solution = new Solution();
        solution.AddReagent(reagent, comp.InjectionAmount);
        if (!_blood.TryAddToBloodstream(host, solution))
            return false;
        _adminLog.Add(LogType.ForceFeed, LogImpact.Medium,
            $"{ToPrettyString(actor):user} injected {ToPrettyString(host):target} with {comp.InjectionAmount}u of {reagent} as borer {ToPrettyString(worm):borer}");
        comp.Points -= cost;
        Dirty(worm, comp);
        _reactive.DoEntityReaction(host, solution, ReactionMethod.Injection);
        return true;
    }

    private void OnHostStateChanged(EntityUid uid, BorerHostComponent host, MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Dead)
            TryLeave(host.Worm);
        else if (args.NewMobState is MobState.SoftCritical or MobState.HardCritical
            && TryComp<ReserveBorerComponent>(host.Worm, out var comp)
            && TryComp<BorerLinkComponent>(host.Worm, out var link))
            RestoreControl(host.Worm, comp, link);
    }

    private void OnHostTerminating(EntityUid uid, BorerHostComponent host, ref EntityTerminatingEvent args) =>
        TryLeave(host.Worm, hostTerminating: true);

    private void OnWormTerminating(EntityUid uid, ReserveBorerComponent comp, ref EntityTerminatingEvent args) =>
        TryLeave(uid, wormTerminating: true);

    public override void Update(float frameTime)
    {
        var query = EntityQueryEnumerator<ReserveBorerComponent, BorerLinkComponent>();
        while (query.MoveNext(out var uid, out var comp, out var link))
        {
            if (!comp.Infested || link.Host is not {} host || link.Exiting)
                continue;
            if (TerminatingOrDeleted(host))
            {
                TryLeave(uid, hostTerminating: true);
                continue;
            }
            if (_timing.CurTime < link.NextPoint)
                continue;
            if (Sugar(host) > comp.ExpelSugarLimit || _body.GetBodyOrganEntityComps<BrainComponent>(host).Count == 0)
            {
                TryLeave(uid);
                if (Sugar(host) > comp.ExpelSugarLimit)
                    _popup.PopupEntity(Loc.GetString("borer-popup-sugarleave"), uid, uid);
                continue;
            }
            link.NextPoint = _timing.CurTime + TimeSpan.FromSeconds(comp.PointIntervalSeconds);
            if (comp.Points < int.MaxValue)
                comp.Points++;
            Dirty(uid, comp);
            var actor = comp.Controlling ? host : uid;
            if (!_ui.IsUiOpen(actor, BorerUiKey.Key, actor))
                continue;
            if (!TryGetInjectionSource(actor, out _, out _, out _))
            {
                _ui.CloseUi(actor, BorerUiKey.Key);
                _ui.SetUiState(actor, BorerUiKey.Key, null);
                continue;
            }
            if (_ui.TryGetUiState<BorerUiState>(actor, BorerUiKey.Key, out var menu) && !menu.Scan)
                _ui.SetUiState(actor, BorerUiKey.Key, new BorerUiState(false, comp.Points, comp.InjectionAmount, menu.Reagents, menu.Blood));
        }
    }
}
