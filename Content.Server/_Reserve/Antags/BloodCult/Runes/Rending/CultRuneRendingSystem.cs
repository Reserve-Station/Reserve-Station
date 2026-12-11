// Based on wwdpublic (White Dream) Blood Cult
using Content.Server._Reserve.GameTicking.Rules;
using Content.Server._Reserve.GameTicking.Rules.Components;
using Content.Server.Administration.Logs;
using Content.Server.Chat.Systems;
using Content.Server.DoAfter;
using Content.Server.Pinpointer;
using Content.Server.Popups;
using Content.Shared._ES.Camera;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.Runes;
using Content.Shared._Reserve.Antags.BloodCult.Runes.Components;
using Content.Shared._Reserve.Camera;
using Content.Shared._Reserve.Mood;
using Content.Shared.Database;
using Content.Shared.DoAfter;
using Content.Shared.Humanoid;
using Robust.Server.Audio;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Player;
using Robust.Shared.Utility;

namespace Content.Server._Reserve.Antags.BloodCult.Runes.Rending;

public sealed class CultRuneRendingSystem : EntitySystem
{
    [Dependency] private readonly IAdminLogManager _adminLogger = default!;
    [Dependency] private readonly AppearanceSystem _appearance = default!;
    [Dependency] private readonly AudioSystem _audio = default!;
    [Dependency] private readonly ChatSystem _chat = default!;
    [Dependency] private readonly BloodCultRuleSystem _cultRule = default!;
    [Dependency] private readonly DoAfterSystem _doAfter = default!;
    [Dependency] private readonly EntityLookupSystem _lookup = default!;
    [Dependency] private readonly NavMapSystem _navMap = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly ESScreenshakeSystem _screenshake = default!;
    [Dependency] private readonly TransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CultRuneRendingComponent, AfterRunePlaced>(OnRendingRunePlaced);
        SubscribeLocalEvent<CultRuneRendingComponent, InvokeRuneEvent>(OnRendingRuneInvoked);
        SubscribeLocalEvent<CultRuneRendingComponent, RendingRuneDoAfter>(SpawnNarSie);
        SubscribeLocalEvent<CultRuneRendingComponent, ComponentShutdown>(OnRendingShutdown);
    }

    private void OnRendingShutdown(Entity<CultRuneRendingComponent> rune, ref ComponentShutdown args)
    {
        _audio.Stop(rune.Comp.AudioEntity);
        rune.Comp.AudioEntity = null;
    }

    private void OnRendingRunePlaced(Entity<CultRuneRendingComponent> rune, ref AfterRunePlaced args)
    {
        _adminLogger.Add(LogType.AntagSelection, LogImpact.Extreme, $"{ToPrettyString(args.User)} placed Dimensional Rending rune {ToPrettyString(rune)}.");
        var position = _transform.GetMapCoordinates(rune);
        var message = Loc.GetString(
            "blood-cult-rune-rending-drawing-finished",
            ("location", FormattedMessage.RemoveMarkupPermissive(_navMap.GetNearestBeaconString(position))));

        _chat.DispatchGlobalAnnouncement(
            message,
            Loc.GetString("blood-cult-title"),
            true,
            rune.Comp.FinishedDrawingAudio,
            Color.DarkRed);
    }

    private void OnRendingRuneInvoked(Entity<CultRuneRendingComponent> rune, ref InvokeRuneEvent args)
    {
        if (!_cultRule.IsObjectiveFinished())
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-rune-rending-target-alive"), rune, args.User);
            args.Cancel();
            return;
        }

        if (rune.Comp.CurrentDoAfter.HasValue)
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-rune-rending-already-summoning"), rune, args.User);
            args.Cancel();
            return;
        }

        var ev = new RendingRuneDoAfter();
        var argsDoAfterEvent = new DoAfterArgs(EntityManager, args.User, rune.Comp.SummonTime, ev, rune)
        {
            BreakOnMove = true
        };

        if (!_doAfter.TryStartDoAfter(argsDoAfterEvent, out rune.Comp.CurrentDoAfter))
        {
            args.Cancel();
            return;
        }

        _adminLogger.Add(LogType.AntagSelection, LogImpact.Extreme, $"{ToPrettyString(args.User)} started summoning Nar'Sie at {ToPrettyString(rune)}.");
        var message = Loc.GetString(
            "blood-cult-rune-rending-started",
            ("location", FormattedMessage.RemoveMarkupPermissive(_navMap.GetNearestBeaconString(rune.Owner))));
        _chat.DispatchGlobalAnnouncement(
            message,
            Loc.GetString("blood-cult-title"),
            false,
            colorOverride: Color.DarkRed);

        _appearance.SetData(rune, BloodRuneVisuals.Active, true);
        rune.Comp.AudioEntity =
            _audio.PlayGlobal(rune.Comp.SummonAudio, Filter.Broadcast(), false, AudioParams.Default.WithLoop(true));

        var shake = new ESScreenshakeParameters { Trauma = 0.4f, DecayRate = 0.6f, Frequency = 0.02f };
        _screenshake.Screenshake(Filter.Pvs(rune, 2f), shake, null, ESScreenshakeType.General);

        foreach (var mob in _lookup.GetEntitiesInRange<HumanoidAppearanceComponent>(Transform(rune).Coordinates, 10f))
        {
            if (!HasComp<BloodCultistComponent>(mob))
                RaiseLocalEvent(mob, new MoodEffectEvent("BloodCultRendingTerror"));
        }
    }

    private void SpawnNarSie(Entity<CultRuneRendingComponent> rune, ref RendingRuneDoAfter args)
    {
        rune.Comp.CurrentDoAfter = null;
        _audio.Stop(rune.Comp.AudioEntity);
        rune.Comp.AudioEntity = null;
        _appearance.SetData(rune, BloodRuneVisuals.Active, false);
        if (args.Cancelled)
        {
            _chat.DispatchGlobalAnnouncement(
                Loc.GetString("blood-cult-rune-rending-prevented"),
                Loc.GetString("blood-cult-title"),
                false,
                colorOverride: Color.DarkRed);
            return;
        }

        _adminLogger.Add(LogType.AntagSelection, LogImpact.Extreme, $"Nar'Sie summoned by {ToPrettyString(args.User)} at {ToPrettyString(rune)}.");
        var shake = new ESScreenshakeParameters { Trauma = 0.9f, DecayRate = 0.4f, Frequency = 0.015f };
        _screenshake.Screenshake(Filter.Broadcast(), shake, null, ESScreenshakeType.General);

        var ev = new BloodCultNarsieSummoned();
        RaiseLocalEvent(ev);
        Spawn(rune.Comp.NarsiePrototype, _transform.GetMapCoordinates(rune));
    }
}
