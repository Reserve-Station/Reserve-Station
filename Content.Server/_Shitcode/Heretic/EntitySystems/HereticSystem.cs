// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server.GameTicking.Rules;
using Content.Server._Reserve.Heretic.Components.PathSpecific;
using Content.Server._Reserve.Heretic.Systems;
using Content.Server._Reserve.Heretic.Systems.PathSpecific;
using Content.Server.Heretic.Components;
using Content.Server.Heretic.Components.PathSpecific;
using Content.Server.Heretic.EntitySystems.PathSpecific;
using Content.Shared.Heretic;
using Content.Goobstation.Common.Religion;
using Content.Goobstation.Shared.ManifestListings;
using Content.Goobstation.Shared.Religion;
using Content.Goobstation.Shared.Religion.Nullrod;
using Content.Server.Chat.Managers;
using Content.Server.Chat.Systems;
using Robust.Shared.Player;
using Content.Server.Hands.Systems;
using Content.Server.Polymorph.Components;
using Content.Server.Revolutionary.Components;
using Content.Server.Store.Systems;
using Content.Shared.Actions;
using Content.Shared.Actions.Components;
using Content.Shared.Actions.Events;
using Content.Shared.Antag;
using Content.Shared.Chat;
using Content.Shared.Eye;
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Humanoid;
using Content.Shared.Jaunt;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.NPC.Prototypes;
using Content.Shared.NPC.Systems;
using Content.Shared.Random.Helpers;
using Content.Shared.Roles.Jobs;
using Content.Shared.Store;
using Content.Shared.Store.Components;
using Content.Shared.Tag;
using Robust.Shared.Utility;
using Content.Server._Reserve.Heretic.Components;
using Content.Server._Goobstation.Objectives.Components;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.Ghoul;
using Content.Shared._Reserve.Heretic.Events;
using Content.Shared._Reserve.Heretic.Rituals;
using Content.Shared._Shitcode.Heretic.Systems;
using Robust.Server.GameStates;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Player;
using Robust.Shared.Random;

using System.Numerics;
using Robust.Shared.Prototypes;
using Content.Shared.Heretic.Prototypes;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Goobstation.Common.Physics;
using Content.Server.Body.Systems;
using Content.Server.Antag;
using Content.Server.Roles;

using Content.Shared._Reserve.Heretic.Components;

namespace Content.Server.Heretic.EntitySystems;

public sealed partial class HereticSystem : SharedHereticSystem
{
/* Reserve: removed
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedMindSystem _mind = default!;
    [Dependency] private readonly StoreSystem _store = default!;
    [Dependency] private readonly ChatSystem _chat = default!;
    [Dependency] private readonly SharedEyeSystem _eye = default!;
    [Dependency] private readonly AntagSelectionSystem _antag = default!;
    [Dependency] private readonly SharedJobSystem _job = default!;
    [Dependency] private readonly ActionsSystem _actions = default!;
    [Dependency] private readonly ObjectivesSystem _objectives = default!;
    [Dependency] private readonly HereticRitualSystem _ritual = default!;
    [Dependency] private readonly ActionContainerSystem _actionContainer = default!;
    [Dependency] private readonly NpcFactionSystem _npcFaction = default!;
    [Dependency] private readonly HandsSystem _hands = default!;
*/
    // Reserve start: Trauma heretic
    [Dependency] private IRobustRandom _rand = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedMindSystem _mind = default!;
    [Dependency] private StoreSystem _store = default!;
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private SharedEyeSystem _eye = default!;
    [Dependency] private AntagSelectionSystem _antag = default!;
    [Dependency] private SharedJobSystem _job = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private ActionContainerSystem _actionContainer = default!;
    [Dependency] private NpcFactionSystem _npcFaction = default!;
    [Dependency] private HandsSystem _hands = default!;
    [Dependency] private HereticRuleSystem _rule = default!;
    [Dependency] private SharedHereticRitualSystem _ritual = default!;
    [Dependency] private PvsOverrideSystem _pvs = default!;
    [Dependency] private IChatManager _chatMan = default!;
    // Reserve end

/* Reserve: removed
    [Dependency] private readonly IRobustRandom _rand = default!;
    [Dependency] private readonly IPlayerManager _playerMan = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly IChatManager _chatMan = default!;
    [Dependency] private readonly IConfigurationManager _cfg = default!;
*/
    // Reserve start: Trauma heretic
    [Dependency] private EntityQuery<HereticMinionComponent> _minionQuery = default!;
    [Dependency] private EntityQuery<HereticActionComponent> _hereticActionQuery = default!;
    [Dependency] private EntityQuery<ChangeUseDelayOnAscensionComponent> _changeUseDelayQuery = default!;
    [Dependency] private EntityQuery<HumanoidAppearanceComponent> _humanoidQuery = default!;
    [Dependency] private EntityQuery<HereticSacrificeTargetComponent> _targetQuery = default!;
    // Reserve end

/* Reserve: removed
    private float _timer;
    private const float PassivePointCooldown = 20f * 60f;
    private bool _ascensionRequiresObjectives;
*/
    private const int HereticVisFlags = (int) VisibilityFlags.EldritchInfluence; // Reserve: Trauma heretic

/* Reserve: removed
    private const int HereticVisFlags = (int) (VisibilityFlags.EldritchInfluence | VisibilityFlags.EldritchInfluenceSpent);
*/
    // Reserve start: Trauma heretic
    private static readonly Dictionary<SacrificeTargetType, Type> SacrificeTypes = new()
    {
        { SacrificeTargetType.Command, typeof(CommandStaffComponent) },
        { SacrificeTargetType.Security, typeof(SecurityStaffComponent) },
    };

    private List<SacrificeTargetData> _toRemove = new();
    private List<SacrificeTargetData> _toAdd = new();
    // Reserve end

    public static readonly ProtoId<NpcFactionPrototype> HereticFactionId = "Heretic";
    // Reserve start: Trauma heretic
    public static readonly ProtoId<NpcFactionPrototype> NanotrasenFactionId = "NanoTrasen";
    public static readonly ProtoId<TagPrototype> AscensionRitualTag = "RitualAscension";
    public static readonly ProtoId<TagPrototype> FeastOfOwlsRitualTag = "RitualFeastOfOwls";
    // Reserve end

/* Reserve: removed
    public static readonly ProtoId<NpcFactionPrototype> NanotrasenFactionId = "NanoTrasen";
*/
    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnStateChanged(MobStateChangedEvent args)
    {
        if (!TryGetHereticComponent(args.Target, out var heretic, out var mind))
            return;
    // Reserve end

/* Reserve: removed
    public override void Initialize()
    {
        base.Initialize();
*/
        // Reserve start: Trauma heretic
        var newActive = args.NewMobState != MobState.Dead;
        if (heretic.IsActive == newActive)
            return;
        // Reserve end

/* Reserve: removed
        SubscribeLocalEvent<HereticComponent, ComponentStartup>(OnCompStartup);
        SubscribeLocalEvent<HereticComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<HereticComponent, EventHereticUpdateTargets>(OnUpdateTargets);
        SubscribeLocalEvent<HereticComponent, EventHereticRerollTargets>(OnRerollTargets);
        SubscribeLocalEvent<HereticComponent, EventHereticAscension>(OnAscension);
*/
        heretic.IsActive = newActive; // Reserve: Trauma heretic

/* Reserve: removed
        SubscribeLocalEvent<HereticComponent, MindGotRemovedEvent>(OnMindRemoved);
        SubscribeLocalEvent<HereticComponent, MindGotAddedEvent>(OnMindAdded);

        SubscribeLocalEvent<GetVisMaskEvent>(OnGetVisMask);

        SubscribeLocalEvent<HereticStartupEvent>(OnHereticStartup);

        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRestart);

        Subs.CVar(_cfg, GoobCVars.AscensionRequiresObjectives, value => _ascensionRequiresObjectives = value, true);
*/
        // Reserve start: Trauma heretic
        var ev = new HereticStateChangedEvent(mind, !newActive, false);
        foreach (var minion in heretic.Minions)
        {
            RaiseLocalEvent(minion, ref ev);
        }
        // Reserve end
    }

    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnHereticBodyMindAdded(Entity<HereticBodyComponent> ent, ref MindAddedMessage args)
    {
        if (!TryComp<HereticBodyComponent>(ent, out _))
            return;

        EnsureComp<WeakToHolyComponent>(ent);
    }

    [SubscribeLocalEvent]
    private void OnMindAdded(Entity<HereticComponent> ent, ref MindGotAddedEvent args)
    {
        if (!TerminatingOrDeleted(args.Container))
            EnsureComp<WeakToHolyComponent>(args.Container);
        // Reserve end
/* Reserve: removed
        ent.Comp.MansusGraspAction = EntityUid.Invalid;

*/
        if (TerminatingOrDeleted(args.Container))
            return;

/* Reserve: removed
        if (!HasComp<MobStateComponent>(args.Container))
*/
        if (!TryComp(args.Container, out MobStateComponent? mobState)) // Reserve: Trauma heretic
        {
            // Reserve start: Trauma heretic
            if (!ent.Comp.IsActive)
                return;
            // Reserve end
            // Don't kill stargazer if we got temporarily polymorphed
/* Reserve: removed
            if (TryComp(args.Container, out PolymorphedEntityComponent? p) &&
                (!p.Configuration.Forced || p.Configuration.Duration != null))
                return;
*/
            // Reserve start: Trauma heretic
            var temporary = TryComp(args.Container, out PolymorphedEntityComponent? p) &&
                            (!p.Configuration.Forced || p.Configuration.Duration != null) ||
                            HasComp<JauntComponent>(args.Container);
            // Reserve end

/* Reserve: removed
            var ev = new HereticMindDetachedEvent(ent);
*/
            // Reserve start: Trauma heretic
            ent.Comp.IsActive = false;
            var ev = new HereticStateChangedEvent(ent, true, temporary);
            // Reserve end
            foreach (var minion in ent.Comp.Minions)
            {
                RaiseLocalEvent(minion, ref ev);
            }

            return;
        }

        // Reserve start: Trauma heretic
        var newActive = mobState.CurrentState != MobState.Dead;
        if (newActive != ent.Comp.IsActive)
        {
            var ev = new HereticStateChangedEvent(ent, !newActive, false);
            foreach (var minion in ent.Comp.Minions)
            {
                RaiseLocalEvent(minion, ref ev);
            }

            ent.Comp.IsActive = newActive;
        }

        // Reserve end
        SetMinionsMaster(ent, args.Container);
        RaiseKnowledgeEvents(ent, args.Container, false);

// Reserve start: Trauma heretic

        if (!ent.Comp.Ascended)
            return;

        EnsureComp<WeakToHolyComponent>(args.Container);

// Reserve end
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnMindRemoved(Entity<HereticComponent> ent, ref MindGotRemovedEvent args)
    {
/* Reserve: removed
        ent.Comp.MansusGraspAction = EntityUid.Invalid;

*/
        if (TerminatingOrDeleted(args.Container) || !HasComp<MobStateComponent>(args.Container))
            return;

        EnsureComp<HereticBodyComponent>(args.Container); // Reserve: Trauma heretic
        SetMinionsMaster(ent, null);
        RaiseKnowledgeEvents(ent, args.Container, true);
    }

    private void SetMinionsMaster(Entity<HereticComponent> ent, EntityUid? newMaster)
    {
        ent.Comp.Minions = ent.Comp.Minions.Where(Exists).ToHashSet();
        foreach (var uid in ent.Comp.Minions)
        {
/* Reserve: removed
            var minion = EnsureComp<HereticMinionComponent>(uid);
*/
            // Reserve start: Trauma heretic
            if (!_minionQuery.TryComp(uid, out var minion))
                continue;

            // Reserve end
            minion.BoundHeretic = newMaster;
            Dirty(uid, minion);

// Reserve start: Trauma heretic

            if (newMaster == null)
                continue;

            var ev = new SetGhoulBoundHereticEvent(newMaster.Value, ent, null);
            RaiseLocalEvent(uid, ref ev);

// Reserve end
        }
    }

    private void RaiseKnowledgeEvents(Entity<HereticComponent> mind, EntityUid body, bool negative)
    {
        foreach (var ev in mind.Comp.KnowledgeEvents)
        {
            RaiseKnowledgeEvent(body, ev, negative);
        }
    }

    // Reserve start: Trauma heretic
    public override void RaiseKnowledgeEvent(EntityUid uid, HereticKnowledgeEvent ev, bool negative)
    {
        if (negative)
        {
            EntityManager.RemoveComponents(uid, ev.AddedComponents);
            foreach (var effectId in ev.StatusEffects)
            {
                Status.TryRemoveStatusEffect(uid, effectId);
            }
        }
        else
        {
            EntityManager.AddComponents(uid, ev.AddedComponents);
            foreach (var effectId in ev.StatusEffects)
            {
                Status.TryAddStatusEffect(uid, effectId, out _, null, null);
            }
        }
        ev.Negative = negative;
        ev.Heretic = uid;
        RaiseLocalEvent(uid, (object) ev, true);
    }

    protected override void SpawnRituals(Entity<HereticComponent> heretic,
        List<EntProtoId<HereticRitualComponent>> rituals,
        ICommonSession? session)
    {
        base.SpawnRituals(heretic, rituals, session);

        foreach (var ritual in rituals)
        {
            var ritUid = Spawn(ritual);
            Container.Insert(ritUid, heretic.Comp.RitualContainer);
            _ritual.SetOwner(ritUid, heretic);
        }
    }

    [SubscribeLocalEvent]
    // Reserve end
    private void OnHereticStartup(HereticStartupEvent ev)
    {
        foreach (var item in _hands.EnumerateHeld(ev.Heretic))
        {
            if (HasComp<MansusGraspComponent>(item))
                QueueDel(item);
        }

        if (ev.Negative)
            _npcFaction.RemoveFaction(ev.Heretic, HereticFactionId);
        else
        {
            _npcFaction.RemoveFaction(ev.Heretic, NanotrasenFactionId, false);
            _npcFaction.AddFaction(ev.Heretic, HereticFactionId);
        }

        UpdateHereticAura(ev.Heretic); // Reserve: Trauma heretic
        if (!TryComp<EyeComponent>(ev.Heretic, out var eye))
            return;

        var mask = ev.Negative ? eye.VisibilityMask & ~HereticVisFlags : eye.VisibilityMask | HereticVisFlags;
        _eye.SetVisibilityMask(ev.Heretic, mask, eye);
    }

/* Reserve: removed
    private void OnRestart(RoundRestartCleanupEvent ev)
    {
        _timer = 0f;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _timer += frameTime;

        if (_timer < PassivePointCooldown)
            return;

        _timer = 0f;

        var query = EntityQueryEnumerator<HereticComponent, StoreComponent, MindComponent>();
        while (query.MoveNext(out var uid, out var heretic, out var store, out var mind))
        {
            // passive point gain every 20 minutes
            UpdateMindKnowledge((uid, heretic, store, mind), null, 1f);
        }
    }

    public bool ObjectivesAllowAscension(Entity<HereticComponent, MindComponent?> ent)
    {
        if (!_ascensionRequiresObjectives)
            return true;

        if (!Resolve(ent, ref ent.Comp2))
            return false;

        Entity<MindComponent> mindEnt = (ent, ent.Comp2);

        foreach (var objId in ent.Comp1.AllObjectives)
        {
            if (_mind.TryFindObjective(mindEnt.AsNullable(), objId, out var obj) &&
                !_objectives.IsCompleted(obj.Value, mindEnt))
                return false;
        }

        return true;
    }

    public void UpdateMindKnowledge(Entity<HereticComponent, StoreComponent, MindComponent> ent,
*/
    public override void UpdateMindKnowledge(Entity<HereticComponent?, MindComponent?> ent, // Reserve: Trauma heretic
        EntityUid? user,
/* Reserve: removed
        float amount,
*/
        Dictionary<ProtoId<CurrencyPrototype>, FixedPoint2> knowledge, // Reserve: Trauma heretic
        bool showText = true,
        bool playSound = true)
    {
/* Reserve: removed
        var (mindId, heretic, store, mind) = ent;
        var uid = user ?? mind.CurrentEntity;
*/
        base.UpdateMindKnowledge(ent, user, knowledge, showText, playSound); // Reserve: Trauma heretic

/* Reserve: removed
        _store.TryAddCurrency(new Dictionary<string, FixedPoint2> { { "KnowledgePoint", amount } }, mindId, store);
        _store.UpdateUserInterface(uid, mindId, store);
*/
        // Reserve start: Trauma heretic
        var (mindId, heretic, mind) = ent;

        if (!Resolve(mindId, ref heretic, ref mind))
            return;

        var uid = user ?? mind.OwnedEntity;

        if (GetHereticStore(ent) is not { } store)
            return;

        _store.TryAddCurrency(knowledge.ToDictionary(x => x.Key.Id, x => x.Value), store, store);
        _store.UpdateUserInterface(uid, store, store);
        // Reserve end

        if (_mind.TryGetObjectiveComp<HereticKnowledgeConditionComponent>(mindId, out var objective, mind))
/* Reserve: removed
            objective.Researched += amount;
*/
            // Reserve start: Trauma heretic
            objective.Researched += knowledge.Values.Sum().Float();

        UpdateObjectiveProgress((mindId, heretic, mind));
            // Reserve end

        // Reserve start: Trauma heretic
        var mainKnowledgeGain = knowledge.GetValueOrDefault(Currency, 0).Float();
        var couldBreak = heretic.CanBreakBlade;
        var hadAura = heretic.ShouldShowAura;
        heretic.KnowledgeTracker += mainKnowledgeGain;
        Dirty(mindId, heretic);
        var canBreak = heretic.CanBreakBlade;
        var showAura = heretic.ShouldShowAura;
        // Reserve end

        if (!showText && !playSound)
            return;

/* Reserve: removed
        if (!_playerMan.TryGetSessionById(mind.UserId, out var session))
*/
        if (!PlayerMan.TryGetSessionById(mind.UserId, out var session)) // Reserve: Trauma heretic
            return;

        // Reserve start: Trauma heretic
        if (showText)
        {
            var baseMessage = heretic.InfluenceGainBaseMessage;
            var message = _rand.Pick(ProtoMan.Index(heretic.InfluenceGainMessages));
            var size = heretic.InfluenceGainTextFontSize;
            var loc = Loc.GetString(baseMessage, ("size", size), ("text", message));
            SharedChatSystem.UpdateFontSize(size, ref message, ref loc);
            SendServerChatMessage(session, message, loc);
        }
        // Reserve end

        if (playSound)
            _audio.PlayGlobal(heretic.InfluenceGainSound, session);

/* Reserve: removed
        if (!showText)
            return;
*/
/* Reserve: removed
        var baseMessage = heretic.InfluenceGainBaseMessage;
        var message = Loc.GetString(_rand.Pick(heretic.InfluenceGainMessages));
        var size = heretic.InfluenceGainTextFontSize;
        var loc = Loc.GetString(baseMessage, ("size", size), ("text", message));
        SharedChatSystem.UpdateFontSize(size, ref message, ref loc);
        _chatMan.ChatMessageToOne(ChatChannel.Server,
            message,
            loc,
            default,
            false,
            session.Channel,
            canCoalesce: false);
*/
        // Reserve start: Trauma heretic
        if (!canBreak && couldBreak)
            SendNoBreakBladeMessage(heretic, session);

        if (!hadAura && showAura)
            ShowAura(heretic, uid, session, false);
        // Reserve end
    }

/* Reserve: removed
    public void UpdateKnowledge(EntityUid uid,
        float amount,
        bool showText = true,
        bool playSound = true,
        MindContainerComponent? mindContainer = null)
    {
        if (!_mind.TryGetMind(uid, out var mindId, out var mind, mindContainer) ||
            !TryComp(mindId, out StoreComponent? store) || !TryComp(mindId, out HereticComponent? heretic))
            return;

        UpdateMindKnowledge((mindId, heretic, store, mind), uid, amount, showText, playSound);
    }

    public HashSet<ProtoId<TagPrototype>>? TryGetRequiredKnowledgeTags(Entity<HereticComponent> ent)
    {
        if (ent.Comp.KnowledgeRequiredTags.Count > 0 || GenerateRequiredKnowledgeTags(ent))
            return ent.Comp.KnowledgeRequiredTags;

        return null;
    }

    public bool GenerateRequiredKnowledgeTags(Entity<HereticComponent> ent)
    {
        ent.Comp.KnowledgeRequiredTags.Clear();
        var dataset = _proto.Index(ent.Comp.KnowledgeDataset);
        for (var i = 0; i < 4; i++)
        {
            ent.Comp.KnowledgeRequiredTags.Add(_rand.Pick(dataset));
        }

        return ent.Comp.KnowledgeRequiredTags.Count > 0;
    }

*/
    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnCompStartup(Entity<HereticComponent> ent, ref ComponentStartup args)
    {
        foreach (var k in ent.Comp.BaseKnowledge)
        {
/* Reserve: removed
            TryAddKnowledge(ent.AsNullable(), k);
*/
            TryAddKnowledge((ent, null, ent), k); // Reserve: Trauma heretic
        }

/* Reserve: removed
        GenerateRequiredKnowledgeTags(ent);

*/
        RaiseLocalEvent(ent, new EventHereticRerollTargets());
        // Reserve start: Trauma heretic
        // Check for mind comp to prevent test fail
        // Otherwise, heretic depends on entity having mind comp too
        if (HasComp<MindComponent>(ent))
            UpdateHereticCostModifiers(ent.AsNullable());
        // Reserve end
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnShutdown(Entity<HereticComponent> ent, ref ComponentShutdown args)
    {
/* Reserve: removed
        if (!TryComp(ent, out MindComponent? mind) || mind.CurrentEntity is not { } body || TerminatingOrDeleted(body))
            return;

        SetMinionsMaster(ent, null);
        RaiseKnowledgeEvents(ent, body, true);
*/
        // Reserve start: Trauma heretic
        if (TryComp(ent, out MindComponent? mind) && mind.CurrentEntity is { } body && !TerminatingOrDeleted(body))
        {
            SetMinionsMaster(ent, null);
            RaiseKnowledgeEvents(ent, body, true);
        }

        foreach (var target in ent.Comp.SacrificeTargets.ToList())
        {
            RemoveSacrificeTarget((ent.Owner, ent.Comp, mind), target);
        }
        // Reserve end

        if (TerminatingOrDeleted(ent) || !TryComp(ent, out ActionsContainerComponent? container))
            return;

        foreach (var action in container.Container.ContainedEntities.ToList())
        {
            if (HasComp<HereticActionComponent>(action))
                _actionContainer.RemoveAction(action);
        }

// Reserve start: Trauma heretic

        foreach (var ritual in ent.Comp.RitualContainer.ContainedEntities)
        {
            if (!TerminatingOrDeleted(ritual))
                QueueDel(ritual);
        }

// Reserve end
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnGetVisMask(ref GetVisMaskEvent args)
    {
        if (!TryGetHereticComponent(args.Entity, out _, out _))
            return;

        args.VisibilityMask |= HereticVisFlags;
    }

/* Reserve: removed
    #region Internal events (target reroll, ascension, etc.)
*/
    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnShouldTakeHoly(Entity<HereticBodyComponent> ent, ref DamageUnholyEvent ev)
    {
        if (!TryGetHereticComponent(ent.Owner, out var heretic, out _))
            return;

        ev.ShouldTakeHoly |= heretic.Ascended;
    }

    // Reserve end

/* Reserve: removed
    private void OnRerollTargets(Entity<HereticComponent> ent, ref EventHereticRerollTargets args)
*/
    public void UpdateHereticTargets(Entity<HereticComponent, MindComponent?> ent) // Reserve: Trauma heretic
    {
/* Reserve: removed
        // welcome to my linq smorgasbord of doom
        // have fun figuring that out
*/
        // Reserve start: Trauma heretic
        List<EntityUid>? targets = null;
        _toRemove.Clear();
        _toAdd.Clear();
        foreach (var target in ent.Comp1.SacrificeTargets)
        {
            if (TryGetEntity(target.Entity, out var tent) &&
                !TerminatingOrDeleted(tent.Value) && !Paused(tent.Value))
                continue;
        // Reserve end

/* Reserve: removed
        var targets = _antag.GetAliveConnectedPlayers(_playerMan.Sessions)
*/
            // Reserve start: Trauma heretic
            targets ??= GetHereticTargets(ent);

            if (RerollIndividualTarget(ent, target, targets) is { } newTarget)
                _toAdd.Add(newTarget);
            _toRemove.Add(target);
        }

        foreach (var target in _toRemove)
        {
            ent.Comp1.SacrificeTargets.Remove(target);
        }

        foreach (var target in _toAdd)
        {
            ent.Comp1.SacrificeTargets.Add(target);
        }

        HereticTargetsUpdated(ent);
        Dirty(ent, ent.Comp1);
    }

    private List<EntityUid> GetHereticTargets(Entity<HereticComponent> ent)
    {
        return _antag.GetAliveConnectedPlayers(PlayerMan.Sessions)
            // Reserve end
            .Where(IsSessionValid)
            .Select(x => x.AttachedEntity!.Value)
            .ToList();

/* Reserve: removed
        var pickedTargets = new List<EntityUid>();
*/
        // Reserve start: Trauma heretic
        bool IsSessionValid(ICommonSession session)
        {
            if (session.AttachedEntity is not { } uid)
                return false;
        // Reserve end

/* Reserve: removed
        var predicates = new List<Func<EntityUid, bool>>();
*/
            // Reserve start: Trauma heretic
            if (!_humanoidQuery.HasComp(uid))
                return false;
            // Reserve end

/* Reserve: removed
        // pick one command staff
        predicates.Add(HasComp<CommandStaffComponent>);
        // pick one security staff
        predicates.Add(HasComp<SecurityStaffComponent>);
*/
            // Reserve start: Trauma heretic
            if (IsHereticOrGhoul(uid))
                return false;
            // Reserve end

/* Reserve: removed
        // add more predicates here
*/
            // Reserve start: Trauma heretic
            if (_targetQuery.TryComp(uid, out var target) &&
                target.HereticMinds.Contains(ent))
                return false;
            // Reserve end

/* Reserve: removed
        foreach (var predicate in predicates)
*/
            // Reserve start: Trauma heretic
            if (!_mind.TryGetMind(uid, out var mind, out _) ||
                mind == ent.Owner || !_job.MindTryGetJobId(mind, out _))
                return false;

            return true;
        }
    }

    private void HereticTargetsUpdated(Entity<HereticComponent, MindComponent?> ent)
    {
        if (!Resolve(ent, ref ent.Comp2))
            return;

        PlayerMan.TryGetSessionById(ent.Comp2.UserId, out var session);

        foreach (var target in ent.Comp1.SacrificeTargets)
            // Reserve end
        {
/* Reserve: removed
            var list = targets.Where(predicate).ToList();
*/
            // Reserve start: Trauma heretic
            if (!TryGetEntity(target.Entity, out var uid))
                continue;
            EnsureComp<HereticSacrificeTargetComponent>(uid.Value).HereticMinds.Add(ent);
            if (session != null)
                _pvs.AddSessionOverride(uid.Value, session);
        }
    }

    private void RemoveSacrificeTarget(Entity<HereticComponent, MindComponent?> ent, SacrificeTargetData data)
    {
        if (!TryGetEntity(data.Entity, out var uid))
            return;

        if (!TerminatingOrDeleted(uid.Value) && TryComp(uid, out HereticSacrificeTargetComponent? target))
        {
            target.HereticMinds.Remove(ent);
            if (target.HereticMinds.Count == 0)
                RemComp(uid.Value, target);
        }

        if (TerminatingOrDeleted(ent) || !Resolve(ent, ref ent.Comp2, false) ||
            !PlayerMan.TryGetSessionById(ent.Comp2.UserId, out var session))
            return;

        _pvs.RemoveSessionOverride(uid.Value, session);
    }

    private SacrificeTargetData? RerollIndividualTarget(Entity<HereticComponent> ent, SacrificeTargetData data, List<EntityUid>? targets = null)
    {
        RemoveSacrificeTarget(ent, data);

        targets ??= GetHereticTargets(ent);

        if (targets.Count == 0)
            return null;

        var dataType = data.Type;

        EntityUid picked;
        if (SacrificeTypes.TryGetValue(dataType, out var type))
        {
            var list = targets.Where(x => HasComp(x, type)).ToList();
            if (list.Count == 0)
            {
                picked = _rand.Pick(targets);
                dataType = SacrificeTargetType.None;
            }
            else
                picked = _rand.Pick(list);
        }
        else
            picked = _rand.Pick(targets);

        targets.Remove(picked);
        return GetData(picked, dataType);
    }

    [SubscribeLocalEvent]
    private void OnRerollTargets(Entity<HereticComponent> ent, ref EventHereticRerollTargets args)
    {
        foreach (var target in ent.Comp.SacrificeTargets)
        {
            RemoveSacrificeTarget(ent, target);
        }

        ent.Comp.SacrificeTargets.Clear();

        var targets = GetHereticTargets(ent);
        if (targets.Count == 0)
            return;

        var pickedTargets = new List<SacrificeTargetData>();

        foreach (var (type, compType) in SacrificeTypes)
        {
            var list = targets.Where(x => HasComp(x, compType)).ToList();
            // Reserve end

            if (list.Count == 0)
                continue;

            // pick and take
            var picked = _rand.Pick(list);
            targets.Remove(picked);
/* Reserve: removed
            pickedTargets.Add(picked);
*/
            pickedTargets.Add(GetData(picked, type)); // Reserve: Trauma heretic
        }

        // add whatever more until satisfied
        while (pickedTargets.Count < ent.Comp.MaxTargets && targets.Count > 0) // Reserve: Trauma heretic
        {
/* Reserve: removed
            if (targets.Count > 0)
                pickedTargets.Add(_rand.PickAndTake(targets));
*/
            // Reserve start: Trauma heretic
            var picked = _rand.PickAndTake(targets);
            pickedTargets.Add(GetData(picked));
            // Reserve end
        }

/* Reserve: removed
        // leave only unique entityuids
        pickedTargets = pickedTargets.Distinct().ToList();

        ent.Comp.SacrificeTargets = pickedTargets.Select(GetData).OfType<SacrificeTargetData>().ToList();
        Dirty(ent); // update client

        return;

        bool IsSessionValid(ICommonSession session)
        {
            if (!HasComp<HumanoidAppearanceComponent>(session.AttachedEntity))
                return false;

            if (HasComp<GhoulComponent>(session.AttachedEntity.Value))
                return false;

            if (!_mind.TryGetMind(session.AttachedEntity.Value, out var mind, out _) ||
                mind == ent.Owner || !_job.MindTryGetJobId(mind, out _))
                return false;

            return !HasComp<HereticComponent>(mind);
        }
*/
        // Reserve start: Trauma heretic
        ent.Comp.SacrificeTargets = pickedTargets;
        Dirty(ent);
        HereticTargetsUpdated(ent);
        // Reserve end
    }

/* Reserve: removed
    private SacrificeTargetData? GetData(EntityUid uid)
*/
    private SacrificeTargetData GetData(EntityUid uid, SacrificeTargetType type = SacrificeTargetType.None) // Reserve: Trauma heretic
    {
/* Reserve: removed
        if (!TryComp(uid, out HumanoidAppearanceComponent? humanoid))
            return null;

        if (!_mind.TryGetMind(uid, out var mind, out _) || !_job.MindTryGetJobId(mind, out var jobId) || jobId == null)
            return null;

        var hair = (HairStyles.DefaultHairStyle, humanoid.CachedHairColor ?? Color.Black);
        if (humanoid.MarkingSet.TryGetCategory(MarkingCategories.Hair, out var hairMarkings) && hairMarkings.Count > 0)
        {
            var hairMarking = hairMarkings[0];
            hair = (hairMarking.MarkingId, hairMarking.MarkingColors.FirstOrNull() ?? Color.Black);
        }

        var facialHair = (HairStyles.DefaultFacialHairStyle, humanoid.CachedFacialHairColor ?? Color.Black);
        if (humanoid.MarkingSet.TryGetCategory(MarkingCategories.FacialHair, out var facialHairMarkings) &&
            facialHairMarkings.Count > 0)
        {
            var facialHairMarking = facialHairMarkings[0];
            facialHair = (facialHairMarking.MarkingId, facialHairMarking.MarkingColors.FirstOrNull() ?? Color.Black);
        }

        var appearance = new HumanoidCharacterAppearance(hair.Item1,
            hair.Item2,
            facialHair.Item1,
            facialHair.Item2,
            humanoid.EyeColor,
            humanoid.SkinColor,
            humanoid.MarkingSet.GetForwardEnumerator().ToList());

        var profile = new HumanoidCharacterProfile().WithGender(humanoid.Gender)
            .WithSex(humanoid.Sex)
            .WithSpecies(humanoid.Species)
            .WithName(MetaData(uid).EntityName)
            .WithAge(humanoid.Age)
            .WithCharacterAppearance(appearance);

*/
        var netEntity = GetNetEntity(uid);

/* Reserve: removed
        return new SacrificeTargetData { Entity = netEntity, Profile = profile, Job = jobId.Value };
*/
        return new SacrificeTargetData { Entity = netEntity, Name = Name(uid), Type = type }; // Reserve: Trauma heretic
    }

    // notify the crew of how good the person is and play the cool sound :godo:
    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnAscension(Entity<HereticComponent> ent, ref EventHereticAscension args)
    {
        if (!TryComp(ent, out MindComponent? mind) || mind.CurrentEntity is not { } uid)
            return;

        // you've already ascended, man.
        if (ent.Comp.Ascended || !ent.Comp.CanAscend)
            return;

        ent.Comp.Ascended = true;
/* Reserve: removed
        ent.Comp.KnownRituals.Remove("FeastOfOwls");
*/
        RemoveRituals(ent.AsNullable(), [AscensionRitualTag, FeastOfOwlsRitualTag]); // Reserve: Trauma heretic
        ent.Comp.ChosenRitual = null;
        Dirty(ent);

        UpdateHereticAura(uid); // Reserve: Trauma heretic
        // how???
/* Reserve: removed
        if (ent.Comp.CurrentPath == null)
*/
        if (ent.Comp.CurrentPath is not { } path) // Reserve: Trauma heretic
            return;

// Reserve start: Trauma heretic

        // Upgrade passive to level 3
        var ev = new HereticSetPassiveLevelEvent()
        {
            Level = 3,
        };
        RaiseLocalEvent(ent, ev);

// Reserve end

        if (TryComp(ent, out ActionsContainerComponent? container))
        {
/* Reserve: removed
            foreach (var action in container.Container.ContainedEntities)
*/
            foreach (var action in container.Container.ContainedEntities.ToList()) // Reserve: Trauma heretic
            {
/* Reserve: removed
                if (TryComp(action, out ChangeUseDelayOnAscensionComponent? changeUseDelay) &&
                    (changeUseDelay.RequiredPath == null || changeUseDelay.RequiredPath == ent.Comp.CurrentPath))
*/
                // Reserve start: Trauma heretic
                if (!_hereticActionQuery.HasComp(action))
                    continue;

                if (_changeUseDelayQuery.TryComp(action, out var changeUseDelay) &&
                    (changeUseDelay.RequiredPath is not { } required || required == path))
                // Reserve end
                    _actions.SetUseDelay(action, changeUseDelay.NewUseDelay);

// Reserve start: Trauma heretic

                var upgradeEvent = new ActionUpgradeEvent(2, action);
                RaiseLocalEvent(action, upgradeEvent);

// Reserve end
            }
        }

/* Reserve: removed
        var pathLoc = ent.Comp.CurrentPath.ToLower();
*/
        var pathLoc = path.ToString().ToLower(); // Reserve: Trauma heretic
        var ascendSound =
            new SoundPathSpecifier($"/Audio/_Goobstation/Heretic/Ambience/Antag/Heretic/ascend_{pathLoc}.ogg");
        _chat.DispatchGlobalAnnouncement(Loc.GetString($"heretic-ascension-{pathLoc}"),
            Name(uid),
            true,
            ascendSound,
            Color.Pink);

        _rule.SpawnERTOnAscension(); // Reserve: Trauma heretic
    }

/* Reserve: removed
    #endregion
*/
    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnPurchase(Entity<HereticComponent> ent, ref ListingPurchasedEvent args)
    {
        if (!args.Data.IsCostModified || args.Data.Categories.FirstOrNull() is not { } cat)
            return;

        if (!ent.Comp.SideKnowledgeDrafts.TryGetValue(cat, out var amount))
            return;

        if (GetHereticStore(ent) is not { } store)
            return;

        var listings = _store.GetAvailableListings(args.User, store, store);
        foreach (var listing in listings)
        {
            if (listing == args.Data ||
                !listing.Categories.Contains(cat) ||
                !listing.CostModifiersBySourceId.ContainsKey(cat))
                continue;

            listing.RemoveCostModifier(cat);
        }

        var newAmount = Math.Max(amount - 1, 0);
        ent.Comp.SideKnowledgeDrafts[cat] = newAmount;
        if (newAmount > 0)
            UpdateHereticCostModifiers(ent.AsNullable(), store, cat, args.Data);
    }

    public override void UpdateHereticCostModifiers(Entity<HereticComponent?> ent,
        Entity<StoreComponent>? store = null,
        ProtoId<StoreCategoryPrototype>? category = null,
        ListingDataWithCostModifiers? except = null)
    {
        base.UpdateHereticCostModifiers(ent, store, category, except);

        if (!Resolve(ent, ref ent.Comp))
            return;

        store ??= GetHereticStore(ent);

        if (store == null)
            return;

        var allListings = _store.GetAvailableListings(ent, store.Value, store.Value).ToList();

        if (except is { } e)
            allListings.Remove(e);

        // Order listings by category
        var listings = allListings
            .Where(x => x.Categories.FirstOrNull() is { } cat && (category == null || cat == category) &&
                        ent.Comp.SideKnowledgeDrafts.TryGetValue(cat, out var amount) && amount > 0)
            .DistinctBy(x => x.Categories.First())
            .ToDictionary(x => x.Categories.First(),
                x => allListings.Where(y => y.Categories.Intersect(x.Categories).Any()).ToList());

        foreach (var (key, value) in listings)
        {
            if (value.Count == 0 || value.Any(x => x.CostModifiersBySourceId.ContainsKey(key)))
                continue;

            var amount = Math.Min(value.Count, ent.Comp.SideDraftChoiceAmount);
            for (var i = 0; i < amount; i++)
            {
                var listing = _rand.PickAndTake(value);
                listing.AddCostModifier(key, listing.Cost.ToDictionary(x => x.Key, x => -x.Value));
            }
        }
    }

    public override void SendServerChatMessage(ICommonSession session, string message, string wrappedMessage, Color? color = null)
    {
        _chatMan.ChatMessageToOne(ChatChannel.Server, message, wrappedMessage, default, false, session.Channel, color);
    }
    // Reserve end
}
