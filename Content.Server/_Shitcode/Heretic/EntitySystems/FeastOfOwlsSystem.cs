using Content.Server.Chat.Systems;
using Content.Server.GameTicking.Rules;
using Content.Server._Reserve.Heretic.Components;
using Content.Server._Reserve.Heretic.Components.PathSpecific;
using Content.Server._Reserve.Heretic.Systems;
using Content.Server._Reserve.Heretic.Systems.PathSpecific;
using Content.Server.Heretic.Components;
using Content.Server.Heretic.Components.PathSpecific;
using Content.Server.Heretic.EntitySystems.PathSpecific;
using Content.Shared.ActionBlocker;
using Content.Shared.Heretic;
using Content.Server.Jittering;
using Content.Shared.Antag;
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Interaction;
using Content.Shared.Mind.Components;
using Content.Shared.Popups;
using Content.Server.Speech.EntitySystems;
using Content.Shared.Speech.Components;
using Content.Shared.Speech.EntitySystems;
using Content.Shared.StatusEffectNew;
using Content.Shared.Stunnable;
using Content.Shared.Tag;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Reserve.Heretic.Messages;
using Content.Shared._Reserve.Heretic.Rituals;
using Content.Shared._Shitcode.Heretic.Systems;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Timing;

using Robust.Shared.Prototypes;
using Content.Shared.Heretic.Messages;
using Content.Server.Antag;

namespace Content.Server.Heretic.EntitySystems;

/* Reserve: removed
public sealed class FeastOfOwlsSystem : EntitySystem
*/
public sealed partial class FeastOfOwlsSystem : EntitySystem // Reserve: Trauma heretic
{
/* Reserve: removed
    [Dependency] private readonly StatusEffectsSystem _status = default!;
    [Dependency] private readonly JitteringSystem _jitter = default!;
    [Dependency] private readonly StutteringSystem _stutter = default!;
    [Dependency] private readonly StunSystem _stun = default!;
    [Dependency] private readonly ChatSystem _chat = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly HereticSystem _heretic = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
*/
    // Reserve start: Trauma heretic
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private StatusEffectsSystem _status = default!;
    [Dependency] private AntagSelectionSystem _antag = default!;
    [Dependency] private JitteringSystem _jitter = default!;
    [Dependency] private StutteringSystem _stutter = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private HereticSystem _heretic = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private HereticRitualSystem _ritual = default!;
    [Dependency] private ActionBlockerSystem _actionBlocker = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private TagSystem _tag = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private EntityQuery<VocalComponent> _vocalQuery = default!;

    private readonly ProtoId<TagPrototype> _feastOfOwlsTag = "RitualFeastOfOwls";
    private readonly ProtoId<TagPrototype> _ascensionTag = "RitualAscension";

    private static readonly SoundSpecifier BriefingSoundIntense =
        new SoundPathSpecifier("/Audio/_Goobstation/Heretic/Ambience/Antag/Heretic/heretic_gain_intense.ogg");

    [SubscribeLocalEvent]
    private void OnMessage(Entity<HereticRitualRuneComponent> ent, ref FeastOfOwlsMessage args)
    {
        var user = args.Actor;
        if (!args.Accepted)
        {
            _ui.CloseUi(ent.Owner, FeastOfOwlsUiKey.Key, user);
            return;
        }

        if (!_actionBlocker.CanInteract(user, ent.Owner) ||
            !_interaction.InRangeUnobstructed(user, ent.Owner))
            return;

        if (!_heretic.TryGetHereticComponent(user, out var heretic, out var mind))
            return;

        if (HasComp<FeastOfOwlsComponent>(user))
            return;

        if (heretic.ChosenRitual is not { } chosen ||
            !_tag.HasTag(chosen, _feastOfOwlsTag))
            return;

        if (heretic.Ascended)
        {
            _popup.PopupEntity(Loc.GetString("heretic-ritual-fail-already-ascended"), user, user);
            return;
        }

        if (!heretic.CanAscend)
        {
            _popup.PopupEntity(Loc.GetString("heretic-ritual-fail-cannot-ascend"), user, user);
            return;
        }

        _ui.CloseUi(ent.Owner, FeastOfOwlsUiKey.Key, user);

        heretic.CanAscend = false;
        heretic.ChosenRitual = null;
        _heretic.RemoveRituals((mind, heretic), [_feastOfOwlsTag, _ascensionTag]);
        _heretic.UpdateHereticAura(user);
        Dirty(mind, heretic);

        _ritual.RitualSuccess(ent, user, false);

        _antag.SendBriefing(user,
            Loc.GetString("feast-of-owls-briefing"),
            Color.Red,
            BriefingSoundIntense);

        EnsureComp<FeastOfOwlsComponent>(user);
    }
    // Reserve end

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

/* Reserve: removed
        var vocalQuery = GetEntityQuery<VocalComponent>();
        var query = EntityQueryEnumerator<FeastOfOwlsComponent, StatusEffectsComponent, MindContainerComponent>();
        while (query.MoveNext(out var uid, out var comp, out var status, out var mindContainer))
*/
        // Reserve start: Trauma heretic
        var now = _timing.CurTime;

        var query = EntityQueryEnumerator<FeastOfOwlsComponent, MindContainerComponent>();
        while (query.MoveNext(out var uid, out var comp, out var mindContainer))
        // Reserve end
        {
            if (comp.CurrentStep >= comp.Reward)
            {
                RemCompDeferred(uid, comp);
                continue;
            }

/* Reserve: removed
            comp.ElapsedTime += frameTime;

            if (comp.ElapsedTime < comp.Timer)
*/
            if (comp.NextUpdate > now) // Reserve: Trauma heretic
                continue;

/* Reserve: removed
            comp.ElapsedTime = 0f;
*/
            comp.NextUpdate = now + comp.Timer; // Reserve: Trauma heretic

            if (comp.CurrentStep + 1 < comp.Reward && !_stun.TryUpdateParalyzeDuration(uid, comp.ParalyzeTime))
            {
/* Reserve: removed
                _heretic.UpdateKnowledge(uid, comp.Reward - comp.CurrentStep, false, false, mindContainer);
*/
                _heretic.UpdateKnowledge(uid, new() { { SharedHereticSystem.Currency, comp.Reward - comp.CurrentStep } }, false, false, mindContainer); // Reserve: Trauma heretic
                RemCompDeferred(uid, comp);
                continue;
            }

/* Reserve: removed
            _jitter.DoJitter(uid, comp.JitterStutterTime, true, 10f, 10f,  true, status);
            _stutter.DoStutter(uid, comp.JitterStutterTime, true);
*/
            // Reserve start: Trauma heretic
            _jitter.DoJitter(uid, comp.JitterStutterTime, true, 10f, 10f, true);
            _stutter.DoStutter(uid, comp.JitterStutterTime, refresh: true);
            // Reserve end

/* Reserve: removed
            if (vocalQuery.TryGetComponent(uid, out var vocal))
*/
            if (_vocalQuery.TryComp(uid, out var vocal)) // Reserve: Trauma heretic
                _chat.TryEmoteWithChat(uid, vocal.ScreamId);

            _audio.PlayPvs(comp.KnowledgeGainSound, uid);

            _popup.PopupEntity(Loc.GetString("feast-of-owls-knowledge-gaim-message"), uid, uid, PopupType.LargeCaution);

/* Reserve: removed
            _heretic.UpdateKnowledge(uid,  1,  false, false, mindContainer);
*/
            _heretic.UpdateKnowledge(uid, SharedHereticSystem.OneKnowledgePoint, false, false, mindContainer); // Reserve: Trauma heretic

            comp.CurrentStep++;

            if (comp.CurrentStep < comp.Reward)
                continue;

/* Reserve: removed
            _status.TryRemoveStatusEffect(uid, "Stun", status);
            _status.TryRemoveStatusEffect(uid, "KnockedDown", status);
*/
            // Reserve start: Trauma heretic
            _status.TryRemoveStatusEffect(uid, SharedStunSystem.StunId);
            RemComp<KnockedDownComponent>(uid);
            // Reserve end
            RemCompDeferred(uid, comp);
        }
    }
}
