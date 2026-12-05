// Адаптировано из ArcaneSS14/arcane fccc709a1ee41d4471f081014218997f8b7c6548.
using Content.Server._EinsteinEngines.Language;
using Content.Server.DoAfter;
using Content.Server.Popups;
using Content.Shared._EinsteinEngines.Language;
using Content.Shared._Reserve.InteQ;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.Interaction.Events;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.InteQ;

public sealed class InteQLanguageManualSystem : EntitySystem
{
    private static readonly ProtoId<LanguagePrototype> Language = "OldFastCodes";
    private static readonly SoundSpecifier ReadSound = new SoundPathSpecifier("/Audio/Items/Paper/paper_scribble1.ogg");
    [Dependency] private readonly LanguageSystem _language = default!;
    [Dependency] private readonly DoAfterSystem _doAfter = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<InteQLanguageManualComponent, UseInHandEvent>(OnUse);
        SubscribeLocalEvent<InteQLanguageManualComponent, InteQLanguageManualDoAfterEvent>(OnRead);
        SubscribeLocalEvent<InteQLanguageManualComponent, ExaminedEvent>(OnExamine);
    }

    private void OnUse(EntityUid uid, InteQLanguageManualComponent component, UseInHandEvent args)
    {
        if (args.Handled)
            return;
        args.Handled = true;
        if (component.RemainingUses <= 0)
        {
            _popup.PopupEntity(Loc.GetString("inteq-manual-empty"), uid, args.User);
            return;
        }
        if (!TryComp<LanguageKnowledgeComponent>(args.User, out var knowledge))
            return;
        if (knowledge.SpokenLanguages.Contains(Language) && knowledge.UnderstoodLanguages.Contains(Language))
        {
            _popup.PopupEntity(Loc.GetString("inteq-manual-known"), uid, args.User);
            return;
        }
        var read = new DoAfterArgs(EntityManager, args.User, 3f, new InteQLanguageManualDoAfterEvent(), uid, used: uid)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
        };
        if (_doAfter.TryStartDoAfter(read))
            _audio.PlayPvs(ReadSound, uid);
    }

    private void OnRead(EntityUid uid, InteQLanguageManualComponent component, InteQLanguageManualDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || component.RemainingUses <= 0 ||
            !TryComp<LanguageKnowledgeComponent>(args.User, out var knowledge))
            return;
        args.Handled = true;
        if (knowledge.SpokenLanguages.Contains(Language) && knowledge.UnderstoodLanguages.Contains(Language))
            return;
        _language.AddLanguage(args.User, Language);
        component.RemainingUses--;
        _audio.PlayPvs(ReadSound, uid);
    }

    private void OnExamine(EntityUid uid, InteQLanguageManualComponent component, ExaminedEvent args)
    {
        if (args.IsInDetailsRange)
            args.PushMarkup(Loc.GetString("inteq-manual-uses", ("uses", component.RemainingUses)));
    }
}
