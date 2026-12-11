// Based on wwdpublic (White Dream) Blood Cult
using Content.Server.Administration.Logs;
using Content.Server.Body.Systems;
using Content.Server.Chat.Managers;
using Content.Server.Chat.Systems;
using Content.Server.Popups;
using Content.Server.Stunnable;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.Construct;
using Content.Shared._Reserve.Antags.BloodCult.Runes.Components;
using Content.Shared._Reserve.EntityEffects.Effects;
using Content.Shared._Reserve.Mood;
using Content.Shared.Bed.Sleep;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Chat;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Database;
using Content.Shared.Effects;
using Content.Shared.EntityEffects;
using Content.Shared.IdentityManagement;
using Content.Shared.Jittering;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Popups;
using Content.Shared.StatusEffectNew;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Reserve.EntityEffects.Effects;

public sealed partial class BloodCultPurifyEvilSystem : EntityEffectSystem<BloodCultistComponent, BloodCultPurifyEvil>
{
    [Dependency] private readonly IAdminLogManager _adminLogger = default!;
    [Dependency] private readonly IChatManager _chatManager = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly BodySystem _body = default!;
    [Dependency] private readonly ChatSystem _chat = default!;
    [Dependency] private readonly CultNetworkingSystem _cultNetworking = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly SharedColorFlashEffectSystem _color = default!;
    [Dependency] private readonly SharedJitteringSystem _jitter = default!;
    [Dependency] private readonly SharedSolutionContainerSystem _solution = default!;
    [Dependency] private readonly StatusEffectsSystem _statusEffects = default!;
    [Dependency] private readonly StunSystem _stun = default!;

    private static readonly ProtoId<ReagentPrototype> Holywater = "Holywater";
    private const string ScreamEmote = "Scream";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BloodCultistComponent, ComponentShutdown>(OnCultistShutdown);
        SubscribeLocalEvent<BloodCultDeconvertComponent, ComponentStartup>(OnDeconvertStartup);
        SubscribeLocalEvent<RuneDrawerComponent, MeleeHitEvent>(OnRuneDrawerMeleeHit);
    }

    private void OnCultistShutdown(Entity<BloodCultistComponent> entity, ref ComponentShutdown args)
    {
        RemCompDeferred<BloodCultDeconvertComponent>(entity);
        _cultNetworking.DirtyAllCultMembers();
    }

    private void OnDeconvertStartup(Entity<BloodCultDeconvertComponent> ent, ref ComponentStartup args)
    {
        _chat.TryEmoteWithChat(ent, ScreamEmote);
        _stun.TryUpdateParalyzeDuration(ent, TimeSpan.FromSeconds(2));
        _cultNetworking.DirtyAllCultMembers();
    }

    private void OnRuneDrawerMeleeHit(Entity<RuneDrawerComponent> ent, ref MeleeHitEvent args)
    {
        if (!args.IsHit || args.HitEntities.Count == 0)
            return;

        var hitCultist = false;
        foreach (var target in args.HitEntities)
        {
            if (!HasComp<BloodCultistComponent>(target))
                continue;

            hitCultist = true;
            ReduceProgress(target, args.User);
        }

        if (hitCultist)
            args.Handled = true;
    }

    protected override void Effect(Entity<BloodCultistComponent> entity, ref EntityEffectEvent<BloodCultPurifyEvil> args)
    {
        if (HasComp<ConstructComponent>(entity) || HasComp<BloodCultDeconvertComponent>(entity))
            return;

        var now = _timing.CurTime;
        var deconvert = EnsureComp<BloodCultDeconvertComponent>(entity);
        deconvert.DeconversionTime = args.Effect.Time;
        deconvert.DeconversionStartTime = now;
        deconvert.DeconversionEndTime = now + args.Effect.Time;
        deconvert.UpdateTime = args.Effect.UpdateTime;
        deconvert.NextUpdate = now + args.Effect.UpdateTime;
        deconvert.ProgressReductionRate = args.Effect.ProgressReductionRate;
        deconvert.JitterAmplitude = args.Effect.Amplitude;
        deconvert.JitterFrequency = args.Effect.Frequency;
        Dirty(entity, deconvert);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var pauseDelta = TimeSpan.FromSeconds(frameTime);
        var query = EntityQueryEnumerator<BloodCultDeconvertComponent, MobStateComponent>();
        while (query.MoveNext(out var uid, out var comp, out var mobState))
        {
            if (mobState.CurrentState == MobState.Dead)
            {
                comp.DeconversionEndTime += pauseDelta;
                comp.NextUpdate += pauseDelta;
                continue;
            }

            if (now < comp.NextUpdate)
                continue;

            comp.NextUpdate = now + comp.UpdateTime;

            if (!HasComp<BloodCultistComponent>(uid))
            {
                RemCompDeferred(uid, comp);
                continue;
            }

            if (now > comp.DeconversionEndTime)
            {
                DeconvertCultist(uid, comp);
                continue;
            }

            Dirty(uid, comp);
            ApplyProgressSymptoms(uid, comp);
        }
    }

    private void ApplyProgressSymptoms(EntityUid uid, BloodCultDeconvertComponent comp)
    {
        _jitter.DoJitter(uid, comp.UpdateTime, true, comp.JitterAmplitude, comp.JitterFrequency);

        if (_random.Prob(0.1f))
        {
            var speech = Loc.GetString($"blood-cult-deconvert-speech-{_random.Next(1, 9)}");
            _chat.TrySendInGameICMessage(uid, speech, InGameICChatType.Speak, false);
        }

        if (_random.Prob(0.02f))
        {
            _statusEffects.TryAddStatusEffectDuration(uid, SleepingSystem.StatusEffectForcedSleeping, TimeSpan.FromSeconds(5));
            if (TryComp<ActorComponent>(uid, out var actor))
            {
                var seizureMsg = Loc.GetString($"blood-cult-deconvert-seizure-{_random.Next(1, 5)}");
                _chatManager.ChatMessageToOne(ChatChannel.Server, seizureMsg, seizureMsg, uid, false, actor.PlayerSession.Channel, Color.Red);
            }
        }
    }

    private void DeconvertCultist(EntityUid uid, BloodCultDeconvertComponent comp)
    {
        if (TerminatingOrDeleted(uid) || !HasComp<BloodCultistComponent>(uid))
            return;

        _popup.PopupEntity(
            Loc.GetString("blood-cult-deconverted-message-others", ("target", Identity.Entity(uid, EntityManager))),
            uid,
            Filter.PvsExcept(uid),
            true,
            PopupType.Medium);

        var msg = Loc.GetString("blood-cult-deconverted-message-self");
        if (TryComp<ActorComponent>(uid, out var actor))
            _chatManager.ChatMessageToOne(ChatChannel.Server, msg, msg, uid, false, actor.PlayerSession.Channel, Color.Cyan);

        _adminLogger.Add(LogType.AntagSelection, LogImpact.Medium, $"{ToPrettyString(uid)} was purified from Blood Cult by holy water.");
        RemComp<BloodCultistComponent>(uid);
        RaiseLocalEvent(uid, new MoodEffectEvent("BloodCultPurified"));
        RemCompDeferred(uid, comp);
    }

    public void ReduceProgress(EntityUid target, EntityUid? user)
    {
        PurgeStomachHolywater(target);

        if (!TryComp<BloodCultDeconvertComponent>(target, out var deconvert))
            return;

        var filter = Filter.Pvs(target);
        if (user != null)
            filter.RemovePlayerByAttachedEntity(user.Value);

        _color.RaiseEffect(Color.Blue, new List<EntityUid> { target }, filter);

        deconvert.DeconversionEndTime += deconvert.ProgressReductionRate;
        if (deconvert.DeconversionEndTime - _timing.CurTime < deconvert.DeconversionTime)
        {
            Dirty(target, deconvert);
            return;
        }

        _popup.PopupEntity(Loc.GetString("blood-cult-deconvert-cancelled-self"), target, target, PopupType.Medium);
        _popup.PopupEntity(
            Loc.GetString("blood-cult-deconvert-cancelled-others", ("target", Identity.Entity(target, EntityManager))),
            target,
            Filter.PvsExcept(target),
            true,
            PopupType.Medium);
        RemCompDeferred(target, deconvert);
    }

    private void PurgeStomachHolywater(EntityUid target)
    {
        foreach (var stomach in _body.GetBodyOrganEntityComps<StomachComponent>(target))
        {
            if (!_solution.ResolveSolution(stomach.Owner, StomachSystem.DefaultSolutionName, ref stomach.Comp1.Solution, out var sol))
                continue;

            sol.RemoveReagent(Holywater, 5);
            _solution.UpdateChemicals(stomach.Comp1.Solution.Value);
        }
    }
}
