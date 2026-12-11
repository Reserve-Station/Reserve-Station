// Based on wwdpublic (White Dream) Blood Cult
using System.Linq;
using Content.Server._Reserve.GameTicking.Rules.Components;
using Content.Server.Administration.Logs;
using Content.Server.DoAfter;
using Content.Server.Emp;
using Content.Server.GameTicking;
using Content.Shared._ES.Camera;
using Content.Shared._Reserve.Antags.BloodCult.Runes;
using Content.Shared._Reserve.Antags.BloodCult.Runes.Components;
using Content.Shared._Reserve.Camera;
using Content.Shared.Database;
using Content.Shared.DoAfter;
using Robust.Server.GameObjects;
using Robust.Shared.Player;
using Robust.Shared.Random;

namespace Content.Server._Reserve.Antags.BloodCult.Runes.Apocalypse;

public sealed class CultRuneApocalypseSystem : EntitySystem
{
    [Dependency] private readonly IAdminLogManager _adminLogger = default!;
    [Dependency] private readonly ISharedPlayerManager _playerManager = default!;
    [Dependency] private readonly IRobustRandom _random = default!;

    [Dependency] private readonly AppearanceSystem _appearance = default!;
    [Dependency] private readonly DoAfterSystem _doAfter = default!;
    [Dependency] private readonly EmpSystem _emp = default!;
    [Dependency] private readonly GameTicker _gameTicker = default!;
    [Dependency] private readonly ESScreenshakeSystem _screenshake = default!;
    [Dependency] private readonly TransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CultRuneApocalypseComponent, InvokeRuneEvent>(OnApocalypseRuneInvoked);
        SubscribeLocalEvent<CultRuneApocalypseComponent, ApocalypseRuneDoAfter>(OnDoAfter);
    }

    private void OnApocalypseRuneInvoked(Entity<CultRuneApocalypseComponent> ent, ref InvokeRuneEvent args)
    {
        if (ent.Comp.Used || _doAfter.IsRunning(ent.Comp.CurrentDoAfter))
        {
            args.Cancel();
            return;
        }

        var doAfter = new DoAfterArgs(EntityManager, args.User, ent.Comp.InvokeTime, new ApocalypseRuneDoAfter(), ent)
        {
            BreakOnMove = true,
            BlockDuplicate = true
        };

        if (!_doAfter.TryStartDoAfter(doAfter, out ent.Comp.CurrentDoAfter))
            args.Cancel();
    }

    private void OnDoAfter(Entity<CultRuneApocalypseComponent> ent, ref ApocalypseRuneDoAfter args)
    {
        ent.Comp.CurrentDoAfter = null;
        if (args.Cancelled || args.Handled || ent.Comp.Used || EntityQuery<BloodCultRuleComponent>().FirstOrDefault() is not { } cultRule)
            return;

        args.Handled = true;
        ent.Comp.Used = true;
        _appearance.SetData(ent, BloodRuneVisuals.Active, true);
        _adminLogger.Add(LogType.AntagSelection, LogImpact.Extreme, $"{ToPrettyString(args.User)} activated Apocalypse rune {ToPrettyString(ent)}.");

        var shake = new ESScreenshakeParameters { Trauma = 0.7f, DecayRate = 0.5f, Frequency = 0.02f };
        _screenshake.Screenshake(Filter.Broadcast(), shake, null, ESScreenshakeType.General);

        _emp.EmpPulse(
            _transform.GetMapCoordinates(ent),
            ent.Comp.EmpRange,
            ent.Comp.EmpEnergyConsumption,
            TimeSpan.FromSeconds(ent.Comp.EmpDuration));

        foreach (var guaranteedEvent in ent.Comp.GuaranteedEvents)
            _gameTicker.StartGameRule(guaranteedEvent);

        var requiredCultistsThreshold = MathF.Floor(_playerManager.PlayerCount * ent.Comp.CultistsThreshold);
        var totalCultists = cultRule.Cultists.Count;
        if (totalCultists >= requiredCultistsThreshold)
            return;

        var (randomEvent, repeatTimes) = _random.Pick(ent.Comp.PossibleEvents);
        for (var i = 0; i < repeatTimes; i++)
            _gameTicker.StartGameRule(randomEvent);
    }
}
