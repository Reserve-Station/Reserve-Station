using System.Linq;
using Content.Server.Antag;
using Content.Server.Antag.Components;
using Content.Server.GameTicking.Rules;
using Content.Server.Objectives.Components;
using Content.Shared.GameTicking.Components;
using Content.Shared.Mind;
using Content.Shared.Mobs.Systems;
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

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ExterminatorRuleComponent, AntagSelectEntityEvent>(OnSelectEntity);
        SubscribeLocalEvent<ExterminatorRuleComponent, AfterAntagEntitySelectedEvent>(OnSelected);
        SubscribeLocalEvent<ExterminatorRuleComponent, AntagSelectLocationEvent>(OnLocation);
        SubscribeLocalEvent<ExterminatorRuleComponent, BeforeTakeAntagGhostRoleEvent>(OnBeforeTakeRole);
    }

    /// <summary>Creates a ghost role whose objective is the specified living character.</summary>
    public bool TryCreateTargetedSpawner(EntityUid target, out EntityUid rule)
    {
        rule = default;
        if (!_mind.TryGetMind(target, out var mindId, out var mind) ||
            !GetTargets().Contains((mindId, mind)) ||
            Transform(target).MapUid is null)
            return false;

        rule = GameTicker.AddGameRule("TerminatorSpawn");
        Comp<ExterminatorRuleComponent>(rule).TargetMind = mindId;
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
        if (GetTargets().Count == 0)
        {
            Comp<AntagSelectionComponent>(uid).AssignmentComplete = true;
            ForceEndSelf(uid, gameRule);
        }
    }

    private HashSet<Entity<MindComponent>> GetTargets(EntityUid? exclude = null)
    {
        var targets = _mind.GetAliveHumans(exclude);
        targets.RemoveWhere(target => target.Comp.OwnedEntity is not { } body ||
            HasComp<AntagImmuneComponent>(body) ||
            HasComp<ExterminatorFleshComponent>(body) ||
            HasComp<ExterminatorEndoskeletonComponent>(body));
        return targets;
    }

    private void OnLocation(Entity<ExterminatorRuleComponent> ent, ref AntagSelectLocationEvent args)
    {
        if (args.Session == null && HasComp<GhostRoleAntagSpawnerComponent>(args.Entity))
        {
            ent.Comp.Spawner = args.Entity;
            if (GetTargets().Count == 0 || HasComp<EndedGameRuleComponent>(ent))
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
        var allTargets = GetTargets();
        if (allTargets.Count == 0 || (ent.Comp.TargetMind is { } fixedTarget &&
            !allTargets.Any(candidate => candidate.Owner == fixedTarget)))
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
