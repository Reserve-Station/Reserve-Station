// Based on wwdpublic (White Dream) Blood Cult
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Content.Goobstation.Common.Conversion;
using Content.Goobstation.Common.Religion;
using Content.Goobstation.Shared.Religion;
using Content.Server._EinsteinEngines.Language;
using Content.Server._Reserve.Administration;
using Content.Server._Reserve.Antags.BloodCult.Items.BloodSpear;
using Content.Server._Reserve.Antags.BloodCult.Objectives;
using Content.Server._Reserve.GameTicking.Rules.Components;
using Content.Server.Actions;
using Content.Server.Administration.Logs;
using Content.Server.Antag;
using Content.Server.Antag.Components;
using Content.Server.Body.Systems;
using Content.Server.Chat.Managers;
using Content.Server.GameTicking;
using Content.Server.GameTicking.Rules;
using Content.Server.Hands.Systems;
using Content.Server.Mind;
using Content.Server.Objectives.Systems;
using Content.Server.Pinpointer;
using Content.Server.Polymorph.Systems;
using Content.Server.Roles;
using Content.Server.RoundEnd;
using Content.Shared._EinsteinEngines.Silicon.Components;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.Components;
using Content.Shared._Reserve.Antags.BloodCult.Construct;
using Content.Shared._Reserve.Antags.BloodCult.CultItem;
using Content.Shared._Reserve.Antags.BloodCult.Spells;
using Content.Shared._Reserve.Mood;
using Content.Shared._Starlight.CollectiveMind;
using Content.Shared.Chat;
using Content.Shared.Cloning.Events;
using Content.Shared.Cuffs.Components;
using Content.Shared.Database;
using Content.Shared.GameTicking.Components;
using Content.Shared.Humanoid;
using Content.Shared.Inventory;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Mindshield.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.NPC.Systems;
using Content.Shared.Polymorph;
using Content.Shared.Roles.Components;
using Robust.Server.Containers;
using Robust.Server.GameObjects;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Random;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._Reserve.GameTicking.Rules;

public sealed class BloodCultRuleSystem : GameRuleSystem<BloodCultRuleComponent>
{
    [Dependency] private readonly IAdminLogManager _adminLogger = default!;
    [Dependency] private readonly IChatManager _chatManager = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IRobustRandom _random = default!;

    [Dependency] private readonly ActionsSystem _actions = default!;
    [Dependency] private readonly AntagSelectionSystem _antagSelection = default!;
    [Dependency] private readonly BloodSpearSystem _bloodSpear = default!;
    [Dependency] private readonly BodySystem _body = default!;
    [Dependency] private readonly CollectiveMindUpdateSystem _collectiveMind = default!;
    [Dependency] private readonly ContainerSystem _container = default!;
    [Dependency] private readonly HandsSystem _hands = default!;
    [Dependency] private readonly InventorySystem _inventory = default!;
    [Dependency] private readonly LanguageSystem _language = default!;
    [Dependency] private readonly NavMapSystem _navMap = default!;
    [Dependency] private readonly NpcFactionSystem _faction = default!;
    [Dependency] private readonly MindSystem _mind = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly PolymorphSystem _polymorph = default!;
    [Dependency] private readonly RoleSystem _role = default!;
    [Dependency] private readonly RoundEndSystem _roundEnd = default!;
    [Dependency] private readonly TargetObjectiveSystem _targetObjective = default!;
    [Dependency] private readonly TransformSystem _transform = default!;

    private static readonly Color AnnounceColor = Color.FromHex("#dc143c");

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BloodCultRuleComponent, AfterAntagEntitySelectedEvent>(AfterEntitySelected);

        SubscribeLocalEvent<BloodCultistRoleComponent, GetBriefingEvent>(OnGetBriefing);

        SubscribeLocalEvent<BloodCultistComponent, ComponentInit>(OnCultistComponentInit);
        SubscribeLocalEvent<BloodCultistComponent, ComponentRemove>(OnCultistComponentRemoved);
        SubscribeLocalEvent<BloodCultistComponent, MobStateChangedEvent>(OnCultistsStateChanged);
        SubscribeLocalEvent<BloodCultistComponent, CloningEvent>(OnClone);
        SubscribeLocalEvent<BloodCultistComponent, PolymorphedEvent>(OnPolymorphed);
        SubscribeLocalEvent<BloodCultistComponent, BeforeConversionEvent>(OnBeforeConversion);
        SubscribeLocalEvent<BloodCultistComponent, GetAdminAntagNoteEvent>(OnAdminAntagNote);

        SubscribeLocalEvent<BloodCultNarsieSummoned>(OnNarsieSummon);
    }

    #region EventHandlers

    private void AfterEntitySelected(Entity<BloodCultRuleComponent> ent, ref AfterAntagEntitySelectedEvent args) =>
        MakeCultist(args.EntityUid, ent);

    private void OnBeforeConversion(Entity<BloodCultistComponent> ent, ref BeforeConversionEvent args) =>
        args.Blocked = true;

    private void OnAdminAntagNote(Entity<BloodCultistComponent> ent, ref GetAdminAntagNoteEvent args)
    {
        var isLeader = HasComp<BloodCultistLeaderComponent>(ent);
        var isConstruct = HasComp<ConstructComponent>(ent);
        args.Note = isConstruct
            ? Loc.GetString("blood-cult-admin-note-construct")
            : Loc.GetString(isLeader ? "blood-cult-admin-note-leader" : "blood-cult-admin-note-member");
    }

    private void OnPolymorphed(Entity<BloodCultistComponent> ent, ref PolymorphedEvent args)
    {
        if (TerminatingOrDeleted(args.NewEntity) || HasComp<BloodCultistComponent>(args.NewEntity))
            return;

        _polymorph.CopyPolymorphComponent<BloodCultistComponent>(ent, args.NewEntity);

        if (HasComp<BloodCultSpellsHolderComponent>(ent))
            _polymorph.CopyPolymorphComponent<BloodCultSpellsHolderComponent>(ent, args.NewEntity);

        if (HasComp<BloodCultistLeaderComponent>(ent))
            _polymorph.CopyPolymorphComponent<BloodCultistLeaderComponent>(ent, args.NewEntity);

        var query = QueryActiveRules();
        while (query.MoveNext(out _, out var cult, out _))
        {
            _faction.RemoveFaction(args.NewEntity, cult.NanoTrasenFaction);
            _faction.AddFaction(args.NewEntity, cult.BloodCultFaction);
        }
    }

    private void OnCultistComponentInit(Entity<BloodCultistComponent> cultist, ref ComponentInit args)
    {
        RaiseLocalEvent(cultist, new MoodEffectEvent("BloodCultFocused"));
        _language.AddLanguage(cultist, cultist.Comp.CultLanguageId);

        var weak = EnsureComp<WeakToHolyComponent>(cultist);
        weak.AlwaysTakeHoly = true;
        Dirty(cultist, weak);

        var isConstruct = HasComp<ConstructComponent>(cultist);
        var query = QueryActiveRules();
        while (query.MoveNext(out _, out var cult, out _))
        {
            var cm = EnsureComp<CollectiveMindComponent>(cultist);
            cm.Channels.Add(cult.CollectiveMindChannel);
            cm.DefaultChannel ??= cult.CollectiveMindChannel;
            _collectiveMind.UpdateCollectiveMind(cultist, cm);
            Dirty(cultist, cm);

            if (isConstruct)
                continue;

            if (!cult.Cultists.Contains(cultist))
                cult.Cultists.Add(cultist);

            if (cult.WinCondition == CultWinCondition.Failure)
                cult.WinCondition = CultWinCondition.Draw;

            UpdateCultStage(cult);
        }
    }

    private void OnCultistComponentRemoved(Entity<BloodCultistComponent> cultist, ref ComponentRemove args)
    {
        var query = QueryActiveRules();
        while (query.MoveNext(out _, out var cult, out _))
        {
            cult.Cultists.Remove(cultist);

            if (cult.CultLeader == cultist.Owner)
            {
                cult.CultLeader = null;
                cult.LeaderSelected = false;
            }

            if (!TerminatingOrDeleted(cultist.Owner))
            {
                if (TryComp<CollectiveMindComponent>(cultist.Owner, out var cm))
                {
                    cm.Channels.Remove(cult.CollectiveMindChannel);
                    if (cm.DefaultChannel == cult.CollectiveMindChannel)
                        cm.DefaultChannel = null;
                    _collectiveMind.UpdateCollectiveMind(cultist.Owner, cm);
                    Dirty(cultist.Owner, cm);
                }

                _faction.RemoveFaction(cultist.Owner, cult.BloodCultFaction);
                _faction.AddFaction(cultist.Owner, cult.NanoTrasenFaction);
            }

            UpdateCultStage(cult);
        }

        CheckWinCondition();

        if (TerminatingOrDeleted(cultist.Owner))
            return;

        RemoveAllCultItems(cultist);
        RemoveCultistAppearance(cultist);
        RemoveObjectiveAndRole(cultist.Owner);
        RemComp<BloodCultistLeaderComponent>(cultist.Owner);
        RaiseLocalEvent(cultist.Owner, new MoodRemoveEffectEvent("BloodCultFocused"));
        _language.RemoveLanguage(cultist.Owner, cultist.Comp.CultLanguageId);
        RemComp<WeakToHolyComponent>(cultist.Owner);

        if (!TryComp(cultist, out BloodCultSpellsHolderComponent? powersHolder))
            return;

        foreach (var power in powersHolder.SelectedSpells.ToList())
            _actions.RemoveAction(cultist.Owner, power);

        RemComp<BloodCultSpellsHolderComponent>(cultist.Owner);
    }

    private void OnCultistsStateChanged(Entity<BloodCultistComponent> cultist, ref MobStateChangedEvent args)
    {
        CheckWinCondition();
    }

    private void OnClone(Entity<BloodCultistComponent> cultist, ref CloningEvent args)
    {
        if (!TerminatingOrDeleted(args.CloneUid))
        {
            RemCompDeferred<BloodCultistComponent>(args.CloneUid);
            RemCompDeferred<BloodCultSpellsHolderComponent>(args.CloneUid);
            RemCompDeferred<BloodCultistLeaderComponent>(args.CloneUid);
            RemCompDeferred<PentagramComponent>(args.CloneUid);
            RemCompDeferred<WeakToHolyComponent>(args.CloneUid);
            _language.RemoveLanguage(args.CloneUid, cultist.Comp.CultLanguageId);

            var query = QueryActiveRules();
            while (query.MoveNext(out _, out var cult, out _))
            {
                _faction.RemoveFaction(args.CloneUid, cult.BloodCultFaction);
                _faction.AddFaction(args.CloneUid, cult.NanoTrasenFaction);
            }
        }

        if (args.Settings.ID != "ParadoxCloningSettings")
            RemoveObjectiveAndRole(cultist.Owner);
    }

    private void OnGetBriefing(Entity<BloodCultistRoleComponent> cultist, ref GetBriefingEvent args)
    {
        args.Append(Loc.GetString("blood-cult-role-briefing-short"));
        var rulesQuery = QueryActiveRules();
        while (rulesQuery.MoveNext(out _, out var rule, out _))
        {
            if (!rule.EmergencyMarkersMode)
                continue;

            args.Append(
                Loc.GetString("blood-cult-role-briefing-emergency-rending", ("amount", rule.EmergencyMarkersCount)));
            return;
        }

        var query = EntityQueryEnumerator<RendingRunePlacementMarkerComponent>();
        while (query.MoveNext(out var uid, out var marker))
        {
            if (!marker.IsActive)
                continue;

            var navMapLocation = FormattedMessage.RemoveMarkupPermissive(_navMap.GetNearestBeaconString(uid));
            var coordinates = Transform(uid).Coordinates;
            var msg = Loc.GetString(
                "blood-cult-role-briefing-rending-locations",
                ("location", navMapLocation),
                ("coordinates", coordinates.Position));
            args.Append(msg);
        }
    }

    private void OnNarsieSummon(BloodCultNarsieSummoned ev)
    {
        var rulesQuery = QueryActiveRules();
        while (rulesQuery.MoveNext(out _, out var cult, out _))
        {
            cult.WinCondition = CultWinCondition.Win;
            _roundEnd.EndRound();

            foreach (var ent in cult.Cultists.ToList())
            {
                if (Deleted(ent.Owner) || !TryComp(ent.Owner, out MindContainerComponent? mindContainer) ||
                    !mindContainer.Mind.HasValue)
                    continue;

                var harvester = Spawn(cult.HarvesterPrototype, Transform(ent.Owner).Coordinates);
                _mind.TransferTo(mindContainer.Mind.Value, harvester);
                _body.GibBody(ent);
            }

            return;
        }
    }

    #endregion

    protected override void Started(
        EntityUid uid,
        BloodCultRuleComponent component,
        GameRuleComponent gameRule,
        GameRuleStartedEvent args
    )
    {
        base.Started(uid, component, gameRule, args);

        GetRandomRunePlacements(component);

        if (!SetRandomCultTarget(component))
            component.TargetSacrificed = true;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var query = QueryActiveRules();
        while (query.MoveNext(out var ruleUid, out _, out var cult, out _))
        {
            if (cult.TargetSacrificed || now < cult.NextTargetCheck)
                continue;

            cult.NextTargetCheck = now + TimeSpan.FromSeconds(2);
            ValidateOrRerollTarget((ruleUid, cult));
        }
    }

    protected override void AppendRoundEndText(
        EntityUid uid,
        BloodCultRuleComponent component,
        GameRuleComponent gameRule,
        ref RoundEndTextAppendEvent args
    )
    {
        base.AppendRoundEndText(uid, component, gameRule, ref args);
        var winText = Loc.GetString($"blood-cult-condition-{component.WinCondition.ToString().ToLower()}");
        args.AddLine(winText);

        var constructCount = EntityQuery<ConstructComponent>().Count();
        args.AddLine(Loc.GetString(
            "blood-cult-roundend-stats",
            ("cultists", component.Cultists.Count),
            ("constructs", constructCount),
            ("conversions", component.TotalConversions),
            ("sacrifices", component.TotalSacrifices)));

        args.AddLine(Loc.GetString("blood-cultists-list-start"));

        var sessionData = _antagSelection.GetAntagIdentifiers(uid);
        foreach (var (_, data, name) in sessionData)
        {
            var listing = Loc.GetString("blood-cultists-list-name", ("name", name), ("user", data.UserName));
            args.AddLine(listing);
        }
    }

    public void RecordSacrifice(EntityUid? targetMind = null, EntityUid? targetBody = null)
    {
        var query = QueryActiveRules();
        while (query.MoveNext(out var ruleUid, out _, out var cult, out _))
        {
            cult.TotalSacrifices++;

            if (!cult.TargetSacrificed && IsOfferingTarget(cult, targetMind, targetBody))
            {
                cult.TargetSacrificed = true;
                cult.OfferingTarget = null;
                AnnounceToCult((ruleUid, cult), Loc.GetString("blood-cult-target-sacrificed"));
            }

            return;
        }
    }

    public bool Convert(EntityUid target)
    {
        if (!TryComp(target, out ActorComponent? actor)
            || HasComp<BloodCultistComponent>(target)
            || HasComp<BibleUserComponent>(target)
            || HasComp<MindShieldComponent>(target)
            || HasComp<SiliconComponent>(target))
            return false;

        var convEv = new BeforeConversionEvent(target);
        RaiseLocalEvent(target, ref convEv, true);
        if (convEv.Blocked)
            return false;

        var query = QueryActiveRules();
        while (query.MoveNext(out var ruleUid, out _, out var cult, out _))
        {
            if (!TryComp(ruleUid, out AntagSelectionComponent? antagSelection))
                continue;

            var antagSelectionEnt = (ruleUid, antagSelection);
            if (!_antagSelection.TryGetNextAvailableDefinition(antagSelectionEnt, out var def))
                def = antagSelection.Definitions.Last();

            cult.TotalConversions++;
            _adminLogger.Add(LogType.AntagSelection, LogImpact.High, $"{ToPrettyString(target)} was converted to Blood Cult.");
            _antagSelection.MakeAntag(antagSelectionEnt, actor.PlayerSession, def.Value);
            return true;
        }

        return false;
    }

    public bool IsObjectiveFinished()
    {
        var query = QueryActiveRules();
        while (query.MoveNext(out var ruleUid, out _, out var cult, out _))
        {
            if (cult.TargetSacrificed)
                return true;

            ValidateOrRerollTarget((ruleUid, cult));
            return cult.TargetSacrificed;
        }

        return false;
    }

    private bool IsOfferingTarget(BloodCultRuleComponent cult, EntityUid? targetMind, EntityUid? targetBody)
    {
        if (cult.OfferingTarget is not { } offeringTarget)
            return false;

        if (targetMind == offeringTarget)
            return true;

        return targetBody != null
               && TryComp<MindComponent>(offeringTarget, out var mind)
               && mind.OwnedEntity == targetBody;
    }

    private void ValidateOrRerollTarget(Entity<BloodCultRuleComponent> rule)
    {
        var cult = rule.Comp;
        if (cult.TargetSacrificed)
            return;

        if (cult.OfferingTarget is { } target
            && TryComp<MindComponent>(target, out var mind)
            && mind.OwnedEntity is { } owned
            && !TerminatingOrDeleted(owned)
            && HasComp<MobStateComponent>(owned)
            && !HasComp<BloodCultistComponent>(owned)
            && !_role.MindHasRole<BloodCultistRoleComponent>(target))
        {
            return;
        }

        var hadPreviousTarget = cult.OfferingTarget.HasValue;
        cult.OfferingTarget = null;

        if (SetRandomCultTarget(cult) && cult.OfferingTarget is { } newTarget)
        {
            UpdateObjectivesTarget(newTarget);
            if (hadPreviousTarget)
            {
                var targetName = TryComp<MindComponent>(newTarget, out var newMind)
                    ? newMind.CharacterName ?? Name(newMind.OwnedEntity ?? newTarget)
                    : Name(newTarget);
                AnnounceToCult(rule, Loc.GetString("blood-cult-target-rerolled", ("target", targetName)));
            }
        }
        else
        {
            cult.TargetSacrificed = true;
            if (hadPreviousTarget)
                AnnounceToCult(rule, Loc.GetString("blood-cult-no-valid-target"));
        }
    }

    private void UpdateObjectivesTarget(EntityUid newTarget)
    {
        var objQuery = EntityQueryEnumerator<PickBloodCultTargetComponent>();
        while (objQuery.MoveNext(out var objUid, out _))
            _targetObjective.SetTarget(objUid, newTarget);
    }

    public void AnnounceToCult(Entity<BloodCultRuleComponent> rule, string message)
    {
        var clients = new List<INetChannel>();
        foreach (var cultist in rule.Comp.Cultists)
        {
            if (!TerminatingOrDeleted(cultist.Owner) && TryComp<ActorComponent>(cultist.Owner, out var actor))
                clients.Add(actor.PlayerSession.Channel);
        }

        if (clients.Count == 0)
            return;

        _chatManager.ChatMessageToMany(ChatChannel.Server, message, message, rule, false, true, clients, AnnounceColor);
    }

    public bool TryGetTarget([NotNullWhen(true)] out EntityUid? target)
    {
        target = GetTarget();
        return target is not null;
    }

    public EntityUid? GetTarget()
    {
        var query = QueryActiveRules();
        while (query.MoveNext(out _, out var bloodCultRule, out _))
            if (bloodCultRule.OfferingTarget.HasValue)
                return bloodCultRule.OfferingTarget.Value;

        return null;
    }

    public bool IsTarget(EntityUid entityUid)
    {
        var query = QueryActiveRules();
        while (query.MoveNext(out _, out var rule, out _))
        {
            if (!rule.OfferingTarget.HasValue || !TryComp<MindComponent>(rule.OfferingTarget, out var mind))
                return false;

            return mind.OwnedEntity == entityUid;
        }

        return false;
    }

    public int GetTotalCultists()
    {
        var query = QueryActiveRules();
        while (query.MoveNext(out _, out var rule, out _))
            return rule.Cultists.Count;

        return 0;
    }

    public void RemoveObjectiveAndRole(EntityUid uid)
    {
        if (!_mind.TryGetMind(uid, out var mindId, out var mind))
            return;

        var objectives = mind.Objectives.FindAll(HasComp<PickBloodCultTargetComponent>);
        foreach (var obj in objectives)
            _mind.TryRemoveObjective(mindId, mind, mind.Objectives.IndexOf(obj));

        if (_role.MindHasRole<BloodCultistRoleComponent>(mindId))
            _role.MindRemoveRole<BloodCultistRoleComponent>(mindId);
    }

    public bool CanDrawRendingRune(EntityUid user)
    {
        var ruleQuery = QueryActiveRules();
        while (ruleQuery.MoveNext(out _, out var rule, out _))
            if (rule is { EmergencyMarkersMode: true, EmergencyMarkersCount: > 0 })
                return true;

        var query = EntityQueryEnumerator<RendingRunePlacementMarkerComponent>();
        while (query.MoveNext(out var uid, out var marker))
        {
            if (!marker.IsActive)
                continue;

            var userLocation = Transform(user).Coordinates;
            var placementCoordinates = Transform(uid).Coordinates;
            if (_transform.InRange(placementCoordinates, userLocation, marker.DrawingRange))
                return true;
        }

        return false;
    }

    public bool SetRandomCultTarget(BloodCultRuleComponent rule)
    {
        var potentialTargets = new HashSet<Entity<MindComponent>>();
        foreach (var target in _mind.GetAliveHumans())
        {
            if (target.Comp.OwnedEntity is not { } owned
                || HasComp<BloodCultistComponent>(owned)
                || HasComp<AntagImmuneComponent>(owned)
                || HasComp<BibleUserComponent>(owned)
                || HasComp<SiliconComponent>(owned)
                || _role.MindHasRole<BloodCultistRoleComponent>(target))
                continue;

            potentialTargets.Add(target);
        }

        rule.OfferingTarget = potentialTargets.Count > 0 ? _random.Pick(potentialTargets).Owner : null;
        return rule.OfferingTarget.HasValue;
    }

    public bool TryConsumeNearestMarker(EntityUid user)
    {
        var ruleQuery = QueryActiveRules();
        while (ruleQuery.MoveNext(out _, out var rule, out _))
        {
            if (rule is not { EmergencyMarkersMode: true, EmergencyMarkersCount: > 0 })
                continue;

            rule.EmergencyMarkersCount--;
            return true;
        }

        var userLocation = Transform(user).Coordinates;
        var query = EntityQueryEnumerator<RendingRunePlacementMarkerComponent>();
        while (query.MoveNext(out var markerUid, out var marker))
        {
            if (!marker.IsActive)
                continue;

            var placementCoordinates = Transform(markerUid).Coordinates;
            if (!_transform.InRange(placementCoordinates, userLocation, marker.DrawingRange))
                continue;

            marker.IsActive = false;
            return true;
        }

        return false;
    }

    public EntityUid? GetBloodCultOfferingTarget()
    {
        var query = QueryActiveRules();
        while (query.MoveNext(out _, out var rule, out _))
        {
            if (rule.TargetSacrificed)
                return null;

            if (!rule.OfferingTarget.HasValue && !SetRandomCultTarget(rule))
                continue;

            return rule.OfferingTarget;
        }

        return null;
    }

    public int GetRevivalCharges()
    {
        var query = QueryActiveRules();
        while (query.MoveNext(out _, out var rule, out _))
            return rule.ReviveCharges;

        return 0;
    }

    public void SetRevivalCharges(int reviveCharges)
    {
        var query = QueryActiveRules();
        while (query.MoveNext(out _, out var rule, out _))
        {
            rule.ReviveCharges = reviveCharges;
            return;
        }
    }

    public int GetShuttleCurseCharges()
    {
        var query = QueryActiveRules();
        while (query.MoveNext(out _, out var rule, out _))
            return rule.ShuttleCurseCharges;

        return 0;
    }

    public void SetShuttleCurseCharges(int shuttleCurseCharges)
    {
        var query = QueryActiveRules();
        while (query.MoveNext(out _, out var rule, out _))
        {
            rule.ShuttleCurseCharges = shuttleCurseCharges;
            return;
        }
    }

    private void CheckWinCondition()
    {
        var query = QueryActiveRules();
        while (query.MoveNext(out _, out var cult, out _))
        {
            if (cult.WinCondition == CultWinCondition.Win)
                continue;

            var aliveCultists = cult.Cultists.Count(cultist =>
                !TerminatingOrDeleted(cultist.Owner)
                && !Paused(cultist.Owner)
                && !_mobState.IsDead(cultist));

            if (aliveCultists == 0)
                cult.WinCondition = CultWinCondition.Failure;
            else if (cult.WinCondition == CultWinCondition.Failure)
                cult.WinCondition = CultWinCondition.Draw;
        }
    }

    private void MakeCultist(EntityUid cultist, Entity<BloodCultRuleComponent> rule)
    {
        if (!_mind.TryGetMind(cultist, out var mindId, out var mind))
            return;

        if (rule.Comp.OfferingTarget == mindId)
        {
            rule.Comp.OfferingTarget = null;
            if (SetRandomCultTarget(rule.Comp) && rule.Comp.OfferingTarget is { } newTarget)
            {
                UpdateObjectivesTarget(newTarget);
            }
            else
            {
                rule.Comp.TargetSacrificed = true;
            }
        }

        EnsureComp<BloodCultSpellsHolderComponent>(cultist);

        _faction.RemoveFaction(cultist, rule.Comp.NanoTrasenFaction);
        _faction.AddFaction(cultist, rule.Comp.BloodCultFaction);

        _mind.TryAddObjective(mindId, mind, "KillTargetCultObjective");

        if (rule.Comp.Stage == CultStage.Start || !TryComp<BloodCultistComponent>(cultist, out var cultistComp))
            return;

        if (TryComp<HumanoidAppearanceComponent>(cultist, out var appearanceComponent)
            && appearanceComponent.EyeColor != rule.Comp.EyeColor)
        {
            cultistComp.OriginalEyeColor = appearanceComponent.EyeColor;
            appearanceComponent.EyeColor = rule.Comp.EyeColor;
            Dirty(cultist, appearanceComponent);
        }

        if (rule.Comp.Stage == CultStage.Pentagram)
            EnsureComp<PentagramComponent>(cultist);
    }

    private void GetRandomRunePlacements(BloodCultRuleComponent component)
    {
        var allMarkers = EntityQuery<RendingRunePlacementMarkerComponent>().ToList();
        if (allMarkers.Count == 0)
        {
            component.EmergencyMarkersMode = true;
            component.EmergencyMarkersCount = component.RendingRunePlacementsAmount;
            return;
        }

        var maxRunes = component.RendingRunePlacementsAmount;
        if (allMarkers.Count < component.RendingRunePlacementsAmount)
            maxRunes = allMarkers.Count;

        for (var i = maxRunes; i > 0; i--)
        {
            var marker = _random.PickAndTake(allMarkers);
            marker.IsActive = true;
        }
    }

    private void RemoveAllCultItems(Entity<BloodCultistComponent> cultist)
    {
        _bloodSpear.DetachSpearFromMaster(cultist);

        if (_inventory.TryGetContainerSlotEnumerator(cultist.Owner, out var enumerator))
        {
            while (enumerator.MoveNext(out var container))
                if (container.ContainedEntity != null && HasComp<CultItemComponent>(container.ContainedEntity.Value))
                    _container.Remove(container.ContainedEntity.Value, container, true, true);
        }

        foreach (var item in _hands.EnumerateHeld(cultist.Owner).ToList())
            if (HasComp<CultItemComponent>(item) && !_hands.TryDrop(cultist.Owner, item, null, false, false))
                QueueDel(item);
    }

    private void RemoveCultistAppearance(Entity<BloodCultistComponent> cultist)
    {
        if (TryComp<HumanoidAppearanceComponent>(cultist, out var appearanceComponent))
        {
            appearanceComponent.EyeColor = cultist.Comp.OriginalEyeColor;
            Dirty(cultist, appearanceComponent);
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
            UpdateCultistsAppearance(cultRule, prevStage);
    }

    private void UpdateCultistsAppearance(BloodCultRuleComponent cultRule, CultStage prevStage)
    {
        switch (cultRule.Stage)
        {
            case CultStage.Start:
                foreach (var cultist in cultRule.Cultists)
                    RemoveCultistAppearance(cultist);

                break;
            case CultStage.RedEyes:
                foreach (var cultist in cultRule.Cultists)
                {
                    if (prevStage == CultStage.Pentagram)
                        RemComp<PentagramComponent>(cultist);

                    if (!TryComp<HumanoidAppearanceComponent>(cultist, out var appearanceComponent)
                        || appearanceComponent.EyeColor == cultRule.EyeColor)
                        continue;

                    cultist.Comp.OriginalEyeColor = appearanceComponent.EyeColor;
                    appearanceComponent.EyeColor = cultRule.EyeColor;
                    Dirty(cultist, appearanceComponent);
                }

                break;
            case CultStage.Pentagram:
                foreach (var cultist in cultRule.Cultists)
                    EnsureComp<PentagramComponent>(cultist);

                break;
        }
    }

    private void SelectRandomLeader(BloodCultRuleComponent cultRule)
    {
        if (cultRule.LeaderSelected)
            return;

        var candidates = new List<Entity<BloodCultistComponent>>(cultRule.Cultists);
        candidates.RemoveAll(
            entity =>
                TryComp(entity, out PullableComponent? pullable) && pullable.BeingPulled ||
                TryComp(entity, out CuffableComponent? cuffable) && cuffable.CuffedHandCount > 0);

        if (candidates.Count == 0)
            return;

        var leader = _random.Pick(candidates);
        AddComp<BloodCultistLeaderComponent>(leader);
        cultRule.LeaderSelected = true;
        cultRule.CultLeader = leader;
    }
}
