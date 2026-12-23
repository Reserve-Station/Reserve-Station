using System.Linq;
using Content.Goobstation.Common.Mind;
using Content.Server.Antag;
using Content.Server.Antag.Components;
using Content.Server.GameTicking.Rules;
using Content.Server.Objectives.Components;
using Content.Server.Popups;
using Content.Shared.GameTicking.Components;
using Content.Shared.Humanoid;
using Content.Shared.Mind;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Roles.Jobs;
using Robust.Shared.Utility;
using Robust.Shared.Random;

namespace Content.Server._Reserve.Exterminator;

public sealed class ExterminatorRuleSystem : GameRuleSystem<ExterminatorRuleComponent>
{
    [Dependency] private readonly SharedMindSystem _mind = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly AntagSelectionSystem _selection = default!;
    [Dependency] private readonly SharedJobSystem _jobs = default!;
    [Dependency] private readonly PopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ExterminatorRuleComponent, AntagSelectEntityEvent>(OnSelectEntity);
        SubscribeLocalEvent<ExterminatorRuleComponent, AfterAntagEntitySelectedEvent>(OnSelected);
        SubscribeLocalEvent<ExterminatorRuleComponent, AntagSelectLocationEvent>(OnLocation);
        SubscribeLocalEvent<ExterminatorRuleComponent, BeforeTakeAntagGhostRoleEvent>(OnBeforeTakeRole);
    }

    public bool CanTarget(EntityUid target) => TryGetTargetMind(target, out _) && Transform(target).MapUid is not null;

    /// <summary>Creates a ghost role whose objective is the specified living character.</summary>
    public bool TryCreateTargetedSpawner(EntityUid target, out EntityUid rule)
    {
        rule = default;
        if (!TryGetTargetMind(target, out var mind) || Transform(target).MapUid is null)
            return false;

        rule = GameTicker.AddGameRule("TerminatorSpawn");
        Comp<ExterminatorRuleComponent>(rule).TargetMind = mind.Owner;
        Comp<AntagRandomSpawnComponent>(rule).Coords = Transform(target).Coordinates;
        var selection = Comp<AntagSelectionComponent>(rule);
        // Explicit admin spawn: create exactly one spawner, even outside the normal selection phase.
        selection.AssignmentComplete = true;
        if (!GameTicker.StartGameRule(rule))
            return false;
        _selection.MakeAntag((rule, selection), null, selection.Definitions[0]);
        return true;
    }

    protected override void Started(EntityUid uid, ExterminatorRuleComponent component,
        GameRuleComponent gameRule, GameRuleStartedEvent args)
    {
        base.Started(uid, component, gameRule, args);
        if (GetTargets(includeCritical: true).Count == 0)
        {
            Comp<AntagSelectionComponent>(uid).AssignmentComplete = true;
            ForceEndSelf(uid, gameRule);
        }
    }

    private bool TryGetTargetMind(EntityUid body, out Entity<MindComponent> target,
        EntityUid? exclude = null, bool includeCritical = false)
    {
        target = default;
        if (!HasComp<HumanoidAppearanceComponent>(body) ||
            (!_mobState.IsAlive(body) && !(includeCritical && _mobState.IsCritical(body))) ||
            HasComp<AntagImmuneComponent>(body) ||
            HasComp<ExterminatorFleshComponent>(body) ||
            HasComp<ExterminatorEndoskeletonComponent>(body) ||
            !_mind.TryGetMind(body, out var mindId, out var mind) ||
            mindId == exclude || mind.OwnedEntity != body)
            return false;

        var blocker = new GetAntagSelectionBlockerEvent();
        RaiseLocalEvent(body, ref blocker);
        if (blocker.Blocked)
            return false;

        target = (mindId, mind);
        return true;
    }

    private HashSet<Entity<MindComponent>> GetTargets(EntityUid? exclude = null, bool includeCritical = false)
    {
        var targets = new HashSet<Entity<MindComponent>>();
        var query = EntityQueryEnumerator<HumanoidAppearanceComponent, MobStateComponent>();
        while (query.MoveNext(out var body, out _, out _))
        {
            if (TryGetTargetMind(body, out var mind, exclude, includeCritical))
                targets.Add(mind);
        }

        return targets;
    }

    private void OnLocation(Entity<ExterminatorRuleComponent> ent, ref AntagSelectLocationEvent args)
    {
        if (args.Session == null && HasComp<GhostRoleAntagSpawnerComponent>(args.Entity))
        {
            ent.Comp.Spawner = args.Entity;
            if (GetTargets(includeCritical: true).Count == 0 || HasComp<EndedGameRuleComponent>(ent))
                QueueDel(args.Entity);
        }
    }

    protected override void Ended(EntityUid uid, ExterminatorRuleComponent component,
        GameRuleComponent gameRule, GameRuleEndedEvent args)
    {
        base.Ended(uid, component, gameRule, args);
        if (component.Spawner is { } spawner && Exists(spawner))
            QueueDel(spawner);
    }

    private void OnBeforeTakeRole(Entity<ExterminatorRuleComponent> ent, ref BeforeTakeAntagGhostRoleEvent args)
    {
        EntityUid? exclude = null;
        if (_mind.TryGetMind(args.Player, out var mindId, out _))
            exclude = mindId;
        var targets = GetTargets(exclude);
        if (targets.Count != 0 && (ent.Comp.TargetMind is not { } target ||
            targets.Any(candidate => candidate.Owner == target)))
            return;

        args.Cancelled = true;
        var targetMayReturn = ent.Comp.TargetMind is { } fixedTarget
            ? TryComp<MindComponent>(fixedTarget, out var mind) &&
              mind.OwnedEntity is { } body && HasComp<HumanoidAppearanceComponent>(body) &&
              (_mobState.IsAlive(body) || _mobState.IsCritical(body))
            : GetTargets(includeCritical: true).Count != 0;

        if (targetMayReturn)
        {
            _popup.PopupCursor(Loc.GetString("terminator-target-unavailable-popup"), args.Player, PopupType.Medium);
            return;
        }

        ForceEndSelf(ent, Comp<GameRuleComponent>(ent));
    }

    private void OnSelected(Entity<ExterminatorRuleComponent> ent, ref AfterAntagEntitySelectedEvent args)
    {
        if (!TryComp<TargetOverrideComponent>(args.EntityUid, out var target) ||
            target.Target is not { } targetMind || !TryComp<MindComponent>(targetMind, out var mind))
            return;

        if (ent.Comp.Spawner is { } spawner && Exists(spawner))
            QueueDel(spawner);

        var name = FormattedMessage.EscapeText(mind.CharacterName ?? Loc.GetString("generic-unknown-title"));
        _selection.SendBriefing(args.EntityUid, Loc.GetString("terminator-role-greeting",
            ("target", name), ("job", _jobs.MindTryGetJobName(targetMind))), Color.Red, null);
    }

    private void OnSelectEntity(Entity<ExterminatorRuleComponent> ent, ref AntagSelectEntityEvent args)
    {
        if (args.Handled)
            return;

        EntityUid? exclude = null;
        if (_mind.TryGetMind(args.Session, out var mindId, out _))
            exclude = mindId;

        var targets = GetTargets(exclude);
        if (targets.Count == 0)
            return;

        EntityUid target;
        if (ent.Comp.TargetMind is { } requested)
        {
            if (!TryComp<MindComponent>(requested, out var mind) ||
                mind.OwnedEntity is not { } body ||
                !_mobState.IsAlive(body) ||
                !targets.Contains((requested, mind)))
                return;
            target = requested;
        }
        else
            target = _random.Pick(targets);

        var mob = Spawn("MobHumanTerminator");
        EnsureComp<TargetOverrideComponent>(mob).Target = target;
        args.Entity = mob;
    }
}
