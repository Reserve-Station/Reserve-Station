using System.Collections.Generic;
using System.Linq;
using Content.Goobstation.Common.Body;
using Content.Server.Body.Components;
using Content.Server.Atmos.Components;
using Content.Shared.Chemistry.Reaction;
using Content.Shared.Temperature.Components;
using Content.Server._EinsteinEngines.Language;
using Content.Shared._EinsteinEngines.Language.Components;
using Content.Shared._EinsteinEngines.Language.Events;
using Content.Shared.Body.Components;
using Content.Shared.Destructible;
using Content.Shared.Mind;
using Robust.Shared.Prototypes;
using Robust.Shared.Player;
using Robust.Shared.Random;
using Content.Server.NPC.HTN;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.Mind.Components;
using Content.Server._Reserve.Mood;
using Content.Shared._Reserve.Mood;
using Robust.Shared.Containers;
using Content.Shared._Shitmed.Body.Organ;
using Content.Shared._Shitmed.Medical.Surgery.Consciousness.Components;
using Content.Shared.Nutrition.Components;

namespace Content.Server._Reserve.Exterminator;

public sealed class ExterminatorSystem : EntitySystem
{
    [Dependency] private readonly SharedBodySystem _body = default!;
    [Dependency] private readonly SharedContainerSystem _containers = default!;
    [Dependency] private readonly SharedMindSystem _minds = default!;
    [Dependency] private readonly IPrototypeManager _prototypes = default!;
    [Dependency] private readonly IComponentFactory _componentFactory = default!;
    [Dependency] private readonly LanguageSystem _languages = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    private readonly HashSet<EntityUid> _revealPending = [];

    public override void Initialize()
    {
        SubscribeLocalEvent<ExterminatorFleshComponent, MapInitEvent>(OnFleshInit);
        SubscribeLocalEvent<ExterminatorFleshComponent, DetermineEntityLanguagesEvent>(OnFleshLanguages);
        SubscribeLocalEvent<ExterminatorFleshComponent, BodyPartAddedEvent>(OnPartAdded);
        SubscribeLocalEvent<ExterminatorFleshComponent, BodyPartRemovedEvent>(OnPartRemoved);
        SubscribeLocalEvent<ExterminatorEndoskeletonComponent, MapInitEvent>(OnEndoskeletonInit);
        SubscribeLocalEvent<ExterminatorEndoskeletonComponent, BodyPartAddedEvent>(OnEndoskeletonPartAdded);
        SubscribeLocalEvent<ExterminatorEndoskeletonComponent, DestructionEventArgs>(OnEndoskeletonDestroyed);
        SubscribeLocalEvent<ExterminatorSkullComponent, MapInitEvent>(OnSkullInit);
        SubscribeLocalEvent<ExterminatorSkullComponent, BodyPartAddedEvent>(OnSkullAttached);
        SubscribeLocalEvent<ExterminatorSkullComponent, BodyPartRemovedEvent>(OnSkullDetached);
    }

    private void OnPartAdded(Entity<ExterminatorFleshComponent> ent, ref BodyPartAddedEvent args)
    {
        // Body initialization can run after the shell's MapInit event.
        if (args.Part.Comp.PartType == BodyPartType.Chest)
            EnsureCore(ent.Comp, args.Part.Owner);
    }

    private void EnsureCore(ExterminatorFleshComponent component, EntityUid chest)
    {
        // This is a hidden container, not an organ or a surgery cavity.
        var container = _containers.EnsureContainer<ContainerSlot>(chest, ExterminatorFleshComponent.CoreContainerId);
        if (container.ContainedEntity == null)
            TrySpawnInContainer(component.Endoskeleton, chest, container.ID, out _);
    }

    private void OnPartRemoved(Entity<ExterminatorFleshComponent> ent, ref BodyPartRemovedEvent args)
    {
        if (args.Part.Comp.PartType == BodyPartType.Head)
            _revealPending.Add(ent);
    }

    public override void Update(float frameTime)
    {
        if (_revealPending.Count == 0)
            return;

        // Removing the head can happen during a combat or surgery event.
        // Defer gibbing until the original body-part removal has completed.
        var pending = _revealPending.ToArray();
        _revealPending.Clear();
        foreach (var uid in pending)
        {
            if (!TerminatingOrDeleted(uid) && !EntityManager.IsQueuedForDeletion(uid))
                _body.GibBody(uid);
        }
    }

    private void OnFleshLanguages(Entity<ExterminatorFleshComponent> ent, ref DetermineEntityLanguagesEvent args)
    {
        // Random humanoid appearance can reset the shell's species language knowledge.
        if (_prototypes.TryIndex<EntityPrototype>("BorgChassisGeneric", out var borg) &&
            borg.TryComp(_componentFactory.CompName<LanguageKnowledgeComponent>(), out LanguageKnowledgeComponent? knowledge))
        {
            args.SpokenLanguages.UnionWith(knowledge.SpokenLanguages);
            args.UnderstoodLanguages.UnionWith(knowledge.UnderstoodLanguages);
        }
    }

    private void ApplyBorgLanguages(EntityUid uid)
    {
        if (!_prototypes.TryIndex<EntityPrototype>("BorgChassisGeneric", out var borg) ||
            !borg.TryComp(_componentFactory.CompName<LanguageKnowledgeComponent>(), out LanguageKnowledgeComponent? borgKnowledge))
            return;

        var knowledge = EnsureComp<LanguageKnowledgeComponent>(uid);
        knowledge.SpokenLanguages = borgKnowledge.SpokenLanguages.ToList();
        knowledge.UnderstoodLanguages = borgKnowledge.UnderstoodLanguages.ToList();
        EnsureComp<LanguageSpeakerComponent>(uid);
        _languages.UpdateEntityLanguages(uid);
    }

    private void OnEndoskeletonInit(EntityUid uid, ExterminatorEndoskeletonComponent component, MapInitEvent args)
    {
        RemoveNeeds(uid);
        ApplyBorgLanguages(uid);
    }

    private void OnEndoskeletonPartAdded(Entity<ExterminatorEndoskeletonComponent> ent, ref BodyPartAddedEvent args)
    {
        if (HasComp<ExterminatorSkullComponent>(args.Part.Owner))
            ent.Comp.Skull = args.Part.Owner;
    }

    private void OnEndoskeletonDestroyed(EntityUid uid, ExterminatorEndoskeletonComponent component, DestructionEventArgs args)
    {
        if (component.Skull is { } skull && !TerminatingOrDeleted(skull) &&
            TryComp<BodyPartComponent>(skull, out var head) &&
            (head.Body == uid || head.Body == null))
        {
            if (head.Body == uid)
                _body.TryDetachPart(skull, head);

            if (head.Body == null && !HasComp<ActorComponent>(skull) &&
                _minds.TryGetMind(uid, out var mindId, out var mind) &&
                !_minds.TryGetMind(skull, out _, out _) && TryComp<ExterminatorSkullComponent>(skull, out var core))
            {
                core.SavedMind = mindId;
                _minds.TransferTo(mindId, skull, mind: mind);
            }
        }

        // Drop up to two surviving primary limbs. Their existing damage and materials are preserved.
        var limbs = _body.GetBodyChildren(uid).Where(part =>
            part.Component.PartType is BodyPartType.Arm or BodyPartType.Leg).Select(part => part.Id).ToList();
        _random.Shuffle(limbs);
        foreach (var limb in limbs.Take(2))
            _body.TryDetachPart(limb);
    }

    private void OnSkullInit(EntityUid uid, ExterminatorSkullComponent component, MapInitEvent args)
    {
        ApplyBorgLanguages(uid);
    }

    private void OnSkullAttached(Entity<ExterminatorSkullComponent> ent, ref BodyPartAddedEvent args)
    {
        if (args.Part.Comp.Body is not { } body || TerminatingOrDeleted(body))
            return;

        // The skull works as a brain, so the body is no longer debrained.
        var ev = new BeforeBrainAddedEvent();
        RaiseLocalEvent(body, ref ev);
        if (!ev.Blocked)
            RemComp<DebrainedComponent>(body);

        if (HasComp<ActorComponent>(body) || ent.Comp.SavedMind is not { } saved ||
            !_minds.TryGetMind(ent.Owner, out var mindId, out var mind) || mindId != saved ||
            _minds.TryGetMind(body, out _, out _))
            return;

        _minds.TransferTo(mindId, body, mind: mind);
    }

    private void OnSkullDetached(Entity<ExterminatorSkullComponent> ent, ref BodyPartRemovedEvent args)
    {
        if (args.Part.Comp.Body is not { } oldBody)
            return;

        DebrainBody(oldBody);

        if (TerminatingOrDeleted(ent.Owner) ||
            ent.Comp.SavedMind is not { } saved ||
            !_minds.TryGetMind(oldBody, out var mindId, out var mind) || mindId != saved ||
            _minds.TryGetMind(ent.Owner, out _, out _))
            return;

        _minds.TransferTo(mindId, ent.Owner, mind: mind);
    }

    private void DebrainBody(EntityUid body)
    {
        if (TerminatingOrDeleted(body) || HasComp<ExterminatorEndoskeletonComponent>(body) ||
            _body.TryGetBodyOrganEntityComps<BrainComponent>(body, out _))
            return;

        var ev = new BeforeBrainRemovedEvent();
        RaiseLocalEvent(body, ref ev);
        if (!ev.Blocked)
            EnsureComp<DebrainedComponent>(body);
    }

    private void RemoveNeeds(EntityUid uid)
    {
        RemComp<RespiratorComponent>(uid);
        RemComp<MetabolizerComponent>(uid);
        RemComp<ReactiveComponent>(uid);
        RemComp<BarotraumaComponent>(uid);
        RemComp<TemperatureDamageComponent>(uid);
        RemComp<HungerComponent>(uid);
        RemComp<ThirstComponent>(uid);
        RemComp<ConsciousnessComponent>(uid);
        RemComp<MoodComponent>(uid);
        RemComp<NetMoodComponent>(uid);
    }

    private void OnFleshInit(EntityUid uid, ExterminatorFleshComponent component, MapInitEvent args)
    {
        RemoveNeeds(uid);
        ApplyBorgLanguages(uid);

        // Handles bodies that already have parts when they are initialized.
        if (TryComp<BodyComponent>(uid, out var body) &&
            _body.TryGetRootPart(uid, out var root, body))
            EnsureCore(component, root.Value.Owner);

        // AI-controlled exterminators would otherwise be examined as catatonic.
        if (HasComp<HTNComponent>(uid))
            RemComp<MindExaminableComponent>(uid);
    }
}
