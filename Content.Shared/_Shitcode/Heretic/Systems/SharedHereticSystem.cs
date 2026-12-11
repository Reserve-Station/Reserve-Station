using System.Diagnostics.CodeAnalysis;
using Content.Goobstation.Common.CCVar;
using Content.Goobstation.Common.Conversion;
using Content.Goobstation.Common.Heretic;
using Content.Shared._Reserve.Heretic.Events;
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Actions;
using Content.Shared.Chat;
using Content.Shared.EntityEffects;
using Content.Shared.Heretic;
using Content.Shared.Heretic.Prototypes;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Objectives.Systems;
using Content.Shared.Roles;
using Content.Shared.StatusEffectNew;
using Content.Shared.Store;
using Content.Shared.Store.Components;
using Content.Shared.Tag;
using Content.Shared._Shitcode.Roles;
using Content.Shared._Reserve.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.Ghoul;
using Content.Shared._Reserve.Heretic.Rituals;
using Robust.Shared.Configuration;
using Robust.Shared.Containers;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.Manager;
using Robust.Shared.Timing;

namespace Content.Shared._Shitcode.Heretic.Systems;

public abstract class SharedHereticSystem : EntitySystem
{
    // Reserve start: Trauma shared heretic system
    [Dependency] private readonly IConfigurationManager _cfg = default!;
    [Dependency] private readonly ISerializationManager _serialization = default!;
    [Dependency] private readonly INetManager _net = default!;

    [Dependency] protected readonly IGameTiming Timing = default!;
    [Dependency] protected readonly ISharedChatManager ChatMan = default!;
    [Dependency] protected readonly ISharedPlayerManager PlayerMan = default!;
    [Dependency] protected readonly StatusEffectsSystem Status = default!;
    [Dependency] protected readonly SharedContainerSystem Container = default!;

    [Dependency] private readonly SharedRoleSystem _role = default!;
    [Dependency] private readonly ActionContainerSystem _actionContainer = default!;
    [Dependency] private readonly SharedEntityEffectsSystem _effects = default!;
    [Dependency] private readonly SharedMindSystem _mind = default!;
    [Dependency] private readonly TagSystem _tag = default!;
    [Dependency] private readonly SharedObjectivesSystem _objectives = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;

    private EntityQuery<HereticComponent> _hereticQuery;
    private EntityQuery<GhoulComponent> _ghoulQuery;

    public static readonly ProtoId<CurrencyPrototype> Currency = "KnowledgePoint";
    public static readonly ProtoId<CurrencyPrototype> SideCurrency = "SideKnowledgePoint";

    public static readonly Dictionary<ProtoId<CurrencyPrototype>, FixedPoint2> OneKnowledgePoint = new()
    {
        { Currency, 1 },
    };

    public static readonly Dictionary<ProtoId<CurrencyPrototype>, FixedPoint2> OneKnowledgeOneSidePoint = new()
    {
        { Currency, 1 },
        { SideCurrency, 1 },
    };

    private bool _ascensionRequiresObjectives;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MindContainerComponent, BeforeConversionEvent>(OnBeforeConversion);
        SubscribeLocalEvent<HereticComponent, EventHereticAddKnowledge>(OnAddKnowledge);
        SubscribeLocalEvent<HereticComponent, HereticSetPassiveLevelEvent>(OnSetPassiveLevel);
        SubscribeLocalEvent<HereticComponent, ComponentInit>(OnInit);

        _hereticQuery = GetEntityQuery<HereticComponent>();
        _ghoulQuery = GetEntityQuery<GhoulComponent>();

        Subs.CVar(_cfg, GoobCVars.AscensionRequiresObjectives, value => _ascensionRequiresObjectives = value, true);
    }

    private void OnInit(Entity<HereticComponent> ent, ref ComponentInit args)
    {
        ent.Comp.RitualContainer = Container.EnsureContainer<Container>(ent, "rituals");
    }

    private void OnSetPassiveLevel(Entity<HereticComponent> ent, ref HereticSetPassiveLevelEvent args)
    {
        if (ent.Comp.CurrentPath is not { } path || !TryComp(ent, out MindComponent? mind))
            return;

        var oldLevel = ent.Comp.PassiveLevel;

        if (oldLevel >= args.Level)
            return;

        var couldBreak = ent.Comp.CanBreakBlade;
        var hadAura = ent.Comp.ShouldShowAura;
        ent.Comp.PassiveLevel = args.Level;
        Dirty(ent);

        PlayerMan.TryGetSessionById(mind.UserId, out var session);

        for (var i = oldLevel + 1; i <= args.Level; i++)
        {
            var pathStr = path.ToString();
            var knowledgeId = $"{pathStr}Passive{i}";

            if (_proto.HasIndex<HereticKnowledgePrototype>(knowledgeId))
            {
                TryAddKnowledge((ent, mind, ent.Comp), knowledgeId);
                var passiveDesc = Loc.GetString($"knowledge-path-{pathStr.ToLower()}-passive-desc-{i}");
                var msg = Loc.GetString("heretic-passive-unlock", ("tier", i), ("desc", passiveDesc));
                if (session != null)
                {
                    SendServerChatMessage(session, msg, msg, Color.Lime); // Reserve: server chat message helper
                }
            }
            else
                Log.Error($"Missing heretic passive knowledge prototype: {knowledgeId}");
        }

        if (session == null)
            return;

        var canBreak = ent.Comp.CanBreakBlade;
        var showAura = ent.Comp.ShouldShowAura;

        if (!canBreak && couldBreak)
            SendNoBreakBladeMessage(ent.Comp, session);

        if (!hadAura && showAura)
            ShowAura(ent.Comp, mind.OwnedEntity, session, true);
    }

    private void OnAddKnowledge(Entity<HereticComponent> ent, ref EventHereticAddKnowledge args)
    {
        foreach (var knowledge in args.Knowledge)
        {
            TryAddKnowledge((ent, null, ent.Comp), knowledge);
        }
    }

    private void OnBeforeConversion(Entity<MindContainerComponent> ent, ref BeforeConversionEvent args)
    {
        if (TryGetHereticComponent(ent.AsNullable(), out _, out _))
            args.Blocked = true;
    }

    public bool TryGetHereticComponent(
        Entity<MindContainerComponent?> ent,
        [NotNullWhen(true)] out HereticComponent? heretic,
        out EntityUid mind)
    {
        heretic = null;
        return _mind.TryGetMind(ent, out mind, out _, ent.Comp) && _hereticQuery.TryComp(mind, out heretic);
    }

    public bool IsHereticOrGhoul(EntityUid uid)
    {
        return _ghoulQuery.HasComp(uid) || TryGetHereticComponent(uid, out _, out _);
    }

    public bool TryGetRitual(Entity<HereticComponent?> ent,
        string tag,
        [NotNullWhen(true)] out Entity<HereticRitualComponent>? ritual)
    {
        ritual = null;

        if (!Resolve(ent, ref ent.Comp, false))
            return false;

        foreach (var rit in ent.Comp.RitualContainer.ContainedEntities)
        {
            if (!_tag.HasTag(rit, tag) || !TryComp(rit, out HereticRitualComponent? comp))
                continue;

            ritual = (rit, comp);
            return true;
        }

        return false;
    }

    public void RemoveRituals(Entity<HereticComponent?> ent, List<ProtoId<TagPrototype>> tags)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return;

        var toDelete = new List<EntityUid>();
        foreach (var ritual in ent.Comp.RitualContainer.ContainedEntities)
        {
            if (_tag.HasAnyTag(ritual, tags))
                toDelete.Add(ritual);
        }

        foreach (var ritual in toDelete)
        {
            if (ent.Comp.ChosenRitual == ritual)
                ent.Comp.ChosenRitual = null;

            Container.Remove(ritual, ent.Comp.RitualContainer);
            QueueDel(ritual);
        }

        Dirty(ent);
    }

    public void UpdateKnowledge(EntityUid uid,
        Dictionary<ProtoId<CurrencyPrototype>, FixedPoint2> knowledge,
        bool showText = true,
        bool playSound = true,
        MindContainerComponent? mindContainer = null)
    {
        if (!_mind.TryGetMind(uid, out var mindId, out var mind, mindContainer) || !_hereticQuery.TryComp(mindId, out var heretic))
            return;

        UpdateMindKnowledge((mindId, heretic, mind), uid, knowledge, showText, playSound);
    }

    public bool ObjectivesAllowAscension(Entity<HereticComponent> ent)
    {
        return !_ascensionRequiresObjectives || ent.Comp.ObjectivesCompleted;
    }

    public virtual bool TryAddKnowledge(Entity<MindComponent?, HereticComponent?> ent,
        ProtoId<HereticKnowledgePrototype> id,
        EntityUid? body = null)
    {
        if (!Resolve(ent, ref ent.Comp1, ref ent.Comp2, false)) // Reserve: allow offline mind
            return false;

        body ??= ent.Comp1.OwnedEntity;

        var data = _proto.Index(id);

        if (data.MindEvent is { } hereticEv)
        {
            RaiseLocalEvent(ent.Owner, hereticEv);
        }

        if (data.Event != null) // Reserve: record knowledge event even without body
        {
            var ev = _serialization.CreateCopy(data.Event, notNullableOverride: true);
            if (body != null) // Reserve: guard null body
                RaiseKnowledgeEvent(body.Value, ev, false);
            ent.Comp2.KnowledgeEvents.Add(ev);
        }

        if (data.Effects is { } effects && body != null)
        {
            _effects.ApplyEffects(body.Value, effects);
        }

        if (data.ActionPrototypes is { Count: > 0 })
        {
            foreach (var act in data.ActionPrototypes)
            {
                _actionContainer.AddAction(ent.Owner, act);
            }
        }

        if (data.RitualPrototypes is { Count: > 0 })
        {
            PlayerMan.TryGetSessionById(ent.Comp1.UserId, out var ritualSession); // Reserve: safe session lookup
            SpawnRituals((ent, ent.Comp2), data.RitualPrototypes, ritualSession);
        }

        if (data.Path is { } path)
        {
            ent.Comp2.CurrentPath ??= path;

            // make sure we only progress when buying current path knowledge
            if (data.Stage > ent.Comp2.PathStage && path == ent.Comp2.CurrentPath)
            {
                var couldBreak = ent.Comp2.CanBreakBlade;
                var hadAura = ent.Comp2.ShouldShowAura;
                ent.Comp2.PathStage = data.Stage;
                var canBreak = ent.Comp2.CanBreakBlade;
                var showAura = ent.Comp2.ShouldShowAura;

                if (PlayerMan.TryGetSessionById(ent.Comp1.UserId, out var session))
                {
                    if (!canBreak && couldBreak)
                        SendNoBreakBladeMessage(ent.Comp2, session);

                    if (!hadAura && showAura)
                        ShowAura(ent.Comp2, body, session, false);
                }

                UpdateHereticCostModifiers((ent, ent.Comp2));
            }
        }

        if (body != null && GetHereticStore(ent) is { } store)
            UpdateHereticStore(body.Value, store);

        Dirty(ent, ent.Comp2);
        return true;
    }

    public void RemoveAura(EntityUid uid)
    {
        RemCompDeferred<HereticAuraComponent>(uid);
    }

    public void UpdateHereticAura(EntityUid uid)
    {
        if (Timing.ApplyingState || TerminatingOrDeleted(uid))
            return;

        if (!TryGetHereticComponent(uid, out var heretic, out _) || !heretic.ShouldShowAura)
        {
            RemoveAura(uid);
            return;
        }

        var ev = new ShouldHideHereticAuraEvent();
        RaiseLocalEvent(uid, ref ev);
        if (ev.Hide)
        {
            RemoveAura(uid);
            return;
        }

        EnsureComp<HereticAuraComponent>(uid);
    }

    protected virtual void UpdateHereticStore(EntityUid body, Entity<StoreComponent> store) { }

    public virtual void UpdateMindKnowledge(Entity<HereticComponent?, MindComponent?> ent,
        EntityUid? user,
        Dictionary<ProtoId<CurrencyPrototype>, FixedPoint2> knowledge,
        bool showText = true,
        bool playSound = true)
    {
    }

    public virtual void RaiseKnowledgeEvent(EntityUid uid, HereticKnowledgeEvent ev, bool negative) { }

    protected virtual void SpawnRituals(Entity<HereticComponent> heretic,
        List<EntProtoId<HereticRitualComponent>> rituals,
        ICommonSession? session) // Reserve: nullable session
    {
    }

    public virtual void UpdateHereticCostModifiers(Entity<HereticComponent?> ent,
        Entity<StoreComponent>? store = null,
        ProtoId<StoreCategoryPrototype>? category = null,
        ListingDataWithCostModifiers? except = null)
    {
    }

    public void UpdateObjectiveProgress(Entity<HereticComponent, MindComponent> ent)
    {
        // Client throws exceptions when trying to call objective system public api
        // That's why this thing exists in the first place
        if (_net.IsClient)
            return;

        Entity<MindComponent> mindEntity = (ent, ent.Comp2);

        var result = true;

        foreach (var objId in ent.Comp1.AllObjectives)
        {
            if (!_mind.TryFindObjective(mindEntity.AsNullable(), objId, out var objective) ||
                _objectives.IsCompleted(objective.Value, mindEntity))
                continue;

            result = false;
            break;
        }

        if (ent.Comp1.ObjectivesCompleted == result)
            return;

        ent.Comp1.ObjectivesCompleted = result;
        Dirty(ent.Owner, ent.Comp1);
    }

    public void SendNoBreakBladeMessage(HereticComponent heretic, ICommonSession session)
    {
        if (heretic.CanBreakBlade)
            return;

        var msg = Loc.GetString(heretic.BreakBladeAbilityLostMessage);
        SendServerChatMessage(session, msg, msg, Color.Red); // Reserve: server chat message helper
    }

    public void ShowAura(HereticComponent heretic, EntityUid? body, ICommonSession session, bool immediate)
    {
        if (!heretic.ShouldShowAura)
            return;

        if (body is { } uid)
        {
            if (immediate)
                UpdateHereticAura(uid);
            else
                Status.TryUpdateStatusEffectDuration(uid, heretic.HideAuraStatusEffect, heretic.AuraDelayTime);
        }

        var msg = Loc.GetString(immediate ? heretic.AuraVisibleMessageImmediate : heretic.AuraVisibleMessage);
        SendServerChatMessage(session, msg, msg, Color.Red); // Reserve: server chat message helper
    }

    // Reserve start: virtual server chat helper for shared heretic callers
    public virtual void SendServerChatMessage(ICommonSession session, string message, string wrappedMessage, Color? color = null)
    {
    }
    // Reserve end

    public Entity<StoreComponent>? GetHereticStore(EntityUid mind)
    {
        if (!_role.MindHasRole<HereticRoleComponent>(mind, out var role) ||
            !TryComp(role.Value, out StoreComponent? store))
            return null;

        return (role.Value, store);
    }
    // Reserve end
}
