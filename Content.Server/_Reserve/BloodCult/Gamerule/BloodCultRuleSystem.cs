// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using System.Linq;
using Content.Server.Antag;
using Content.Server.Chat.Managers;
using Content.Server.RoundEnd;
using Content.Server.StationEvents.Components;
using Content.Shared.Antag;
using Content.Server.Antag.Components;
using Content.Shared.Chat;
using Content.Shared.Cuffs.Components;
using Content.Server.GameTicking;
using Content.Shared.GameTicking.Components;
using Content.Server.GameTicking.Rules;
using Content.Shared.Body.Systems;
using Content.Shared.Actions;
using Content.Shared._Starlight.CollectiveMind;
using Content.Shared.NPC.Systems;
using Content.Shared.Roles;
using Content.Goobstation.Shared._Reserve.Roles;
using Content.Goobstation.Shared._Reserve.BloodCult.Spells;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Humanoid;
using Content.Shared.Inventory;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Pulling.Components;
using Content.Server.Station.Systems;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.Components;
using Content.Goobstation.Shared._Reserve.BloodCult.Constructs;
using Content.Goobstation.Shared._Reserve.BloodCult.Constructs.SoulShard;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult.Items;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes.Offering;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes.Rending;
using Robust.Shared.Containers;
using Robust.Shared.Player;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Reserve.BloodCult.Gamerule;

public sealed partial class BloodCultRuleSystem : GameRuleSystem<BloodCultRuleComponent>
{
    [Dependency] private BloodCultAreaSystem _area = default!;
    [Dependency] private AntagSelectionSystem _antag = default!;
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private SharedBodySystem _gibbing = default!;
    [Dependency] private SharedRoleSystem _roles = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private NpcFactionSystem _faction = default!;
    private static readonly EntProtoId CultistRole = "MindRoleBloodCultist";
    private static readonly EntProtoId ConstructRole = "MindRoleBloodCultConstruct";
    private static readonly EntProtoId LeaderRole = "MindRoleBloodCultLeader";
    private static readonly EntProtoId SpellsAction = "ActionBloodCultSpells";
    private const string CultFaction = "BloodCult";
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private MobStateSystem _mob = default!;
    [Dependency] private RoundEndSystem _roundEnd = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedMindSystem _mind = default!;
    [Dependency] private StationSystem _station = default!;
    [Dependency] private EntityQuery<ActorComponent> _actorQuery = default!;
    [Dependency] private EntityQuery<BloodCultistComponent> _cultistQuery = default!;
    [Dependency] private EntityQuery<BloodCultLeaderComponent> _leaderQuery = default!;
    [Dependency] private EntityQuery<BloodCultRuleComponent> _query = default!;
    [Dependency] private EntityQuery<BloodCultTargetComponent> _targetQuery = default!;
    [Dependency] private EntityQuery<ConstructComponent> _constructQuery = default!;
    [Dependency] private EntityQuery<SoulShardComponent> _soulShardQuery = default!;

    private static readonly Color AnnounceColor = Color.FromHex("#dc143c");

    private List<EntityUid> _targets = new();
    private TimeSpan _nextTargetCheck;
    private readonly List<Entity<BloodCultRuleComponent>> _expiredTargets = new();

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        if (now < _nextTargetCheck)
            return;

        _nextTargetCheck = now + TimeSpan.FromSeconds(1);
        // Check the actual station membership: a grid notification is opt-in
        // and switching between two off-station grids must not reset the timer.
        _expiredTargets.Clear();
        foreach (var ent in EntityQueryEnumerator<BloodCultTargetComponent>())
        {
            var rule = ent.Comp.Rule;
            if (!_query.TryComp(rule, out var comp) || comp.OfferingTarget != ent.Owner)
                continue;

            if (_station.GetOwningStation(ent.Owner) == comp.Station)
            {
                ent.Comp.NextExiled = null;
                continue;
            }

            ent.Comp.NextExiled ??= now + ent.Comp.ExileTime;
            if (now >= ent.Comp.NextExiled)
                _expiredTargets.Add((rule, comp));
        }

        // Picking a replacement adds a target marker, which invalidates the query.
        foreach (var rule in _expiredTargets)
            PickTarget(rule);

        if (GameTicker.RunLevel != GameRunLevel.InRound)
            return;

        var activeRules = QueryActiveRules();
        while (activeRules.MoveNext(out var uid, out _, out var cultRule, out _))
        {
            if (cultRule.Cultists.Count > 0 && !cultRule.TargetSacrificed && cultRule.OfferingTarget == null)
                PickTarget((uid, cultRule));
        }
    }

    protected override void Started(EntityUid uid, BloodCultRuleComponent comp, GameRuleComponent gameRule, GameRuleStartedEvent args)
    {
        Entity<BloodCultRuleComponent> ent = (uid, comp);

        var stations = _station.GetStations();
        if (stations.Count == 0)
        {
            Log.Warning($"Ending {ToPrettyString(ent)} since there is no station");
            ForceEndSelf(uid, gameRule);
            return;
        }

        if (!stations.Contains(comp.Station))
            comp.Station = _random.Pick(stations);

        _area.SelectAreas((ent, comp));
        PickTarget(ent);
    }

    protected override void AppendRoundEndText(EntityUid uid, BloodCultRuleComponent comp, GameRuleComponent gameRule, ref RoundEndTextAppendEvent args)
    {
        var winText = Loc.GetString($"blood-cult-condition-{comp.WinCondition.ToString().ToLower()}");
        args.AddLine(winText);

        args.AddLine(Loc.GetString("blood-cultists-list-start"));

        var sessionData = _antag.GetAntagIdentifiers(uid);
        foreach (var (_, data, name) in sessionData)
        {
            var lising = Loc.GetString("blood-cultists-list-name", ("name", name), ("user", data.UserName));
            args.AddLine(lising);
        }
    }

    [SubscribeLocalEvent]
    private void OnSacrificed(ref BloodCultSacrificedEvent args)
    {
        var rule = args.Rule;
        if (args.Target != rule.Comp.OfferingTarget)
            return;

        rule.Comp.TargetSacrificed = true;
        DirtyField(rule, rule.Comp, nameof(BloodCultRuleComponent.TargetSacrificed));
        SetOfferingTarget(rule, null);
        AnnounceToCult(rule, Loc.GetString("cult-target-sacrificed-announcement"));
    }

    [SubscribeLocalEvent]
    private void OnNarsieSummoned(ref BloodCultNarsieSummonedEvent args)
    {
        if (_cult.GetRule(args.User) is not { } rule)
        {
            Log.Warning($"Nar'Sie summon ignored for non-cultist {ToPrettyString(args.User)}");
            return;
        }

        if (rule.Comp.NarSieSummoned || !_cult.IsCultist(args.User) || !rule.Comp.TargetSacrificed)
            return;

        rule.Comp.NarSieSummoned = true;
        DirtyField(rule, rule.Comp, nameof(BloodCultRuleComponent.NarSieSummoned));
        rule.Comp.WinCondition = CultWinCondition.Win;
        if (EndsBloodCultRound(rule))
            _roundEnd.EndRound();

        var cultists = rule.Comp.Cultists;
        rule.Comp.Cultists = new();
        foreach (var ent in cultists)
        {
            if (Deleted(ent))
                continue;

            var harvester = Spawn(rule.Comp.HarvesterPrototype, Transform(ent).Coordinates);
            _cult.CopyMember(ent, harvester);
            if (_mind.GetMind(ent) is { } mind)
                _mind.TransferTo(mind, harvester);
            _gibbing.GibBody(ent, gibOrgans: true);
        }
    }

    [SubscribeLocalEvent(before: [typeof(AntagObjectivesSystem)])]
    private void OnAntagEntitySelected(Entity<BloodCultRuleComponent> rule, ref AfterAntagEntitySelectedEvent args)
    {
        var mob = args.EntityUid;
        InitializeMember(rule, mob, false);
        if (args.Def.MindRoles?.Contains(LeaderRole) == true)
        {
            EnsureComp<BloodCultLeaderComponent>(mob);
            rule.Comp.CultLeader = mob;
            rule.Comp.LeaderSelected = true;
        }
        if (!_constructQuery.HasComp(mob) && !_soulShardQuery.HasComp(mob))
        {
            AddCultist(rule.Comp, mob);
            UpdateCultistAppearance(mob, rule.Comp.Stage, rule.Comp.EyeColor);
            UpdateCultStage(rule.Comp);
            if (!rule.Comp.TargetSacrificed && rule.Comp.OfferingTarget == null)
                PickTarget(rule);
        }

        ReassignConvertedTarget(mob);

        // W pvs
        var query = EntityQueryEnumerator<BloodCultMemberComponent>();
        foreach (var ent in query)
        {
            if (ent.Comp.Rule != rule.Owner)
                continue;

            Dirty(ent);

            if (!_cultistQuery.TryComp(ent, out var cultist))
                continue;

            Dirty(ent, cultist);

            if (_leaderQuery.TryComp(ent, out var leader))
                Dirty(ent, leader);
        }
    }

    [SubscribeLocalEvent]
    private void OnCultistRemove(Entity<BloodCultistComponent> cultist, ref ComponentShutdown args)
    {
        if (_cult.GetRule(cultist) is { } rule)
        {
            rule.Comp.Cultists.Remove(cultist);
        }

        CheckRoundShouldEnd();

        if (TerminatingOrDeleted(cultist.Owner))
            return;

        _actions.RemoveAction(cultist.Comp.SpellsMenuAction);
        RemoveAllCultItems(cultist);
        RemoveCultistAppearance(cultist.AsNullable());

        if (_cult.GetSpells(cultist) is { } spells)
        {
            // this should happen anyway from mind events but just incase
            RemComp(spells, spells.Comp);
        }
    }

    [SubscribeLocalEvent]
    private void OnCultistsStateChanged(Entity<BloodCultistComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Dead || args.OldMobState == MobState.Dead)
            CheckRoundShouldEnd();
    }

    [SubscribeLocalEvent]
    private void OnTargetShutdown(Entity<BloodCultTargetComponent> ent, ref ComponentShutdown args)
    {
        var rule = ent.Comp.Rule;
        if (TerminatingOrDeleted(rule) || !_query.TryComp(rule, out var comp) || comp.OfferingTarget != ent.Owner)
            return;

        ent.Comp.Rule = EntityUid.Invalid;

        // gibbed or something pick a new target if it wasn't just sacrificed
        PickTarget((rule, comp));
    }

    public bool Convert(EntityUid rule, EntityUid target, bool construct = false)
    {
        if (!TryComp<AntagSelectionComponent>(rule, out var antag) ||
            !TryComp<BloodCultRuleComponent>(rule, out var cultRule) ||
            !_mind.TryGetMind(target, out var mindId, out var mind))
            return false;

        if (_cult.IsMindCultist(mindId))
            return _cult.MindGetRule(mindId)?.Owner == rule;
        _roles.MindAddRole(mindId, construct ? ConstructRole : CultistRole, mind, true);
        if (!antag.AssignedMinds.Any(pair => pair.Item1 == mindId))
            antag.AssignedMinds.Add((mindId, Name(target)));
        InitializeMember((rule, cultRule), target, construct);
        if (!construct)
        {
            AddCultist(cultRule, target);
            UpdateCultStage(cultRule);
            UpdateCultistAppearance(target, cultRule.Stage, cultRule.EyeColor);
            foreach (var objective in Comp<AntagObjectivesComponent>(rule).Objectives)
                _mind.TryAddObjective(mindId, mind, objective);
        }
        else if (!cultRule.Constructs.Contains(target))
            cultRule.Constructs.Add(target);

        ReassignConvertedTarget(target);
        return true;
    }

    private void ReassignConvertedTarget(EntityUid member)
    {
        if (!_targetQuery.TryComp(member, out var marker) ||
            TerminatingOrDeleted(marker.Rule) ||
            !_query.TryComp(marker.Rule, out var cult) ||
            cult.TargetSacrificed ||
            cult.OfferingTarget != member)
            return;

        // Offering runes reject members of any cult, including a rival's recruits.
        PickTarget((marker.Rule, cult));
    }

    private void InitializeMember(Entity<BloodCultRuleComponent> rule, EntityUid target, bool construct)
    {
        _cult.SetCultRule(target, rule);
        _faction.AddFaction(target, CultFaction);
        var collective = EnsureComp<CollectiveMindComponent>(target);
        collective.Channels.Add(CultFaction);
        Dirty(target, collective);
        if (construct || !_mind.TryGetMind(target, out var mind, out _))
            return;
        var cultist = EnsureComp<BloodCultistComponent>(target);
        EnsureComp<BloodCultSpellsComponent>(mind);
        cultist.SpellsMenuAction ??= _actions.AddAction(target, SpellsAction.Id, container: mind);
    }

    private void AddCultist(BloodCultRuleComponent cult, EntityUid member)
    {
        if (!cult.Cultists.Contains(member))
            cult.Cultists.Add(member);

        if (cult.WinCondition == CultWinCondition.Failure)
            CheckRoundShouldEnd();
    }

    private void CheckRoundShouldEnd()
    {
        if (GameTicker.RunLevel != GameRunLevel.InRound)
            return;

        var hasDefeatedMainCult = false;
        var hasSurvivingCult = false;
        var query = QueryActiveRules();
        while (query.MoveNext(out var uid, out _, out var cult, out _))
        {
            // Summoners become harvesters after a victory, leaving no ordinary cultists.
            if (cult.NarSieSummoned)
                continue;

            if (cult.Cultists.Any(member => !TerminatingOrDeleted(member) &&
                    (_mob.IsAlive(member) || _mob.IsCritical(member))))
            {
                hasSurvivingCult = true;
                if (cult.WinCondition == CultWinCondition.Failure)
                    cult.WinCondition = CultWinCondition.Draw;
                continue;
            }

            hasDefeatedMainCult |= EndsBloodCultRound(uid);
            cult.WinCondition = CultWinCondition.Failure;
        }

        if (hasDefeatedMainCult && !hasSurvivingCult)
            _roundEnd.EndRound();
    }

    private bool EndsBloodCultRound(EntityUid rule)
    {
        if (MetaData(rule).EntityPrototype?.ID != "BloodCult")
            return false;

        return GameTicker.CurrentPreset?.ID is "BloodCult" or "Secret"
            or "SecretPlusMid" or "SecretPlusHigh" or "SecretPlusLowpop";
    }

    private void PickTarget(Entity<BloodCultRuleComponent> rule)
    {
        SetOfferingTarget(rule, rule.Comp.TargetSacrificed ? null : PickTarget(rule.Comp.Station));
    }

    /// <summary>
    /// Update the target, marker, network state and objective titles together.
    /// The local QA scene uses this same path for its offline test subjects.
    /// </summary>
    public void SetOfferingTarget(Entity<BloodCultRuleComponent> rule, EntityUid? target)
    {
        var comp = rule.Comp;
        if (comp.OfferingTarget is { } old && old != target && TryComp<BloodCultTargetComponent>(old, out var marker) && marker.Rule == rule.Owner)
        {
            marker.Rule = EntityUid.Invalid;
            RemCompDeferred<BloodCultTargetComponent>(old);
        }
        comp.OfferingTarget = target;
        DirtyField(rule, comp, nameof(BloodCultRuleComponent.OfferingTarget));
        if (target is { } uid)
        {
            EnsureComp<BloodCultTargetComponent>(uid).Rule = rule;
            AnnounceToCult(rule, Loc.GetString("cult-target-assigned-announcement", ("name", Name(uid))));
        }

        // Null and completed objectives must also refresh, not retain a stale victim.
        var ev = new CultTargetAssignedEvent(rule, target);
        RaiseLocalEvent(ref ev);
    }

    private EntityUid? PickTarget(EntityUid station)
    {
        _targets.Clear();
        // TODO: use mind pools, prioritize command and sec before literally everyone
        var query = EntityQueryEnumerator<ActorComponent, HumanoidAppearanceComponent, MindContainerComponent>();
        while (query.MoveNext(out var uid, out _, out _, out var mc))
        {
            // never include cultists as targets or people off station
            if (TerminatingOrDeleted(uid) || mc.Mind is not { } mind || _cult.IsMindCultist(mind) || _station.GetOwningStation(uid) != station)
                continue;

            // multiple cults cant target the same guy
            if (_targetQuery.HasComp(uid))
                continue;

            _targets.Add(uid);
        }

        return _targets.Count > 0 ? _random.Pick(_targets) : null;
    }

    public void AnnounceToCult(Entity<BloodCultRuleComponent> rule, string message)
    {
        var clients = new List<INetChannel>();
        foreach (var cultist in rule.Comp.Cultists)
        {
            if (_actorQuery.TryComp(cultist, out var actor))
                clients.Add(actor.PlayerSession.Channel);
        }
        var channel = ChatChannel.Server;
        _chat.ChatMessageToMany(channel, message, message, rule, false, true, clients, AnnounceColor);
    }

    private void RemoveAllCultItems(Entity<BloodCultistComponent> cultist)
    {
        if (!_inventory.TryGetContainerSlotEnumerator(cultist.Owner, out var enumerator))
            return;

        while (enumerator.MoveNext(out var container))
        {
            if (container.ContainedEntity != null && HasComp<CultItemComponent>(container.ContainedEntity.Value))
                _container.Remove(container.ContainedEntity.Value, container, true, true);
        }

        foreach (var item in _hands.EnumerateHeld(cultist.Owner))
        {
            if (TryComp(item, out CultItemComponent? cultItem) && !cultItem.AllowUseToEveryone &&
                !_hands.TryDrop(cultist.Owner, item, null, false, false))
                QueueDel(item);
        }
    }

    private void RemoveCultistAppearance(Entity<BloodCultistComponent?> cultist)
    {
        if (!Resolve(cultist, ref cultist.Comp))
            return;

        if (cultist.Comp.OriginalEyeColor is { } eyeColor && TryComp<HumanoidAppearanceComponent>(cultist, out var appearance))
        {
            appearance.EyeColor = eyeColor;
            Dirty(cultist, appearance);
            cultist.Comp.OriginalEyeColor = null;
        }
        RemComp<PentagramComponent>(cultist);
    }

    private void UpdateCultStage(BloodCultRuleComponent cultRule)
    {
        var cultistsCount = cultRule.Cultists.Count;
        var prevStage = cultRule.Stage;

        if (cultistsCount >= cultRule.PentagramThreshold)
        {
            cultRule.Stage = CultStage.Pentagram;
            SelectRandomLeader(cultRule);
        }
        else if (cultistsCount >= cultRule.RedEyeThreshold)
            cultRule.Stage = CultStage.RedEyes;
        else
            cultRule.Stage = CultStage.Start;

        if (cultRule.Stage != prevStage)
            UpdateCultistsAppearance(cultRule);
    }

    private void UpdateCultistsAppearance(BloodCultRuleComponent cultRule)
    {
        var stage = cultRule.Stage;
        var eyeColor = cultRule.EyeColor;
        foreach (var cultist in cultRule.Cultists)
        {
            UpdateCultistAppearance(cultist, stage, eyeColor);
        }
    }

    private void UpdateCultistAppearance(EntityUid uid, CultStage stage, Color ruleEyeColor)
    {
        if (stage == CultStage.Pentagram)
            EnsureComp<PentagramComponent>(uid);
        else
            RemComp<PentagramComponent>(uid);

        if (stage == CultStage.Start)
        {
            RemoveCultistAppearance(uid);
            return;
        }

        if (!TryComp<BloodCultistComponent>(uid, out var cultist) || cultist.OriginalEyeColor != null)
            return;

        if (TryComp<HumanoidAppearanceComponent>(uid, out var appearance))
        {
            cultist.OriginalEyeColor = appearance.EyeColor;
            appearance.EyeColor = ruleEyeColor;
            Dirty(uid, appearance);
        }
    }

    /// <summary>
    ///     A crutch while we have no NORMAL voting system. The DarkRP one fucking sucks.
    /// </summary>
    private void SelectRandomLeader(BloodCultRuleComponent cultRule)
    {
        if (cultRule.LeaderSelected)
            return;

        var candidates = new List<EntityUid>(cultRule.Cultists);
        candidates.RemoveAll(
            entity =>
                TryComp(entity, out PullableComponent? pullable) && pullable.BeingPulled ||
                TryComp(entity, out CuffableComponent? cuffable) && cuffable.CuffedHandCount > 0);

        if (candidates.Count == 0)
            return;

        var leader = _random.Pick(candidates);
        AddComp<BloodCultLeaderComponent>(leader);
        cultRule.LeaderSelected = true;
        cultRule.CultLeader = leader;
    }
}
