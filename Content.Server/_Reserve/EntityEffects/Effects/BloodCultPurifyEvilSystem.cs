// Based on wwdpublic (White Dream) Blood Cult
using System.Threading;
using Content.Server.Administration.Logs;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.EntityEffects.Effects;
using Content.Shared._Reserve.Mood;
using Content.Shared.Database;
using Content.Shared.EntityEffects;
using Content.Shared.Jittering;
using Timer = Robust.Shared.Timing.Timer;

namespace Content.Server._Reserve.EntityEffects.Effects;

public sealed partial class BloodCultPurifyEvilSystem : EntityEffectSystem<BloodCultistComponent, BloodCultPurifyEvil>
{
    [Dependency] private readonly IAdminLogManager _adminLogger = default!;
    [Dependency] private readonly SharedJitteringSystem _jitter = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BloodCultistComponent, ComponentShutdown>(OnCultistShutdown);
    }

    private void OnCultistShutdown(Entity<BloodCultistComponent> entity, ref ComponentShutdown args)
    {
        entity.Comp.DeconvertToken?.Cancel();
        entity.Comp.DeconvertToken?.Dispose();
        entity.Comp.DeconvertToken = null;
    }

    protected override void Effect(Entity<BloodCultistComponent> entity, ref EntityEffectEvent<BloodCultPurifyEvil> args)
    {
        if (entity.Comp.DeconvertToken is not null)
            return;

        _jitter.DoJitter(entity, args.Effect.Time, true, args.Effect.Amplitude, args.Effect.Frequency);

        entity.Comp.DeconvertToken = new CancellationTokenSource();
        var uid = entity.Owner;
        Timer.Spawn(args.Effect.Time, () => DeconvertCultist(uid), entity.Comp.DeconvertToken.Token);
    }

    private void DeconvertCultist(EntityUid uid)
    {
        if (TerminatingOrDeleted(uid) || !HasComp<BloodCultistComponent>(uid))
            return;

        _adminLogger.Add(LogType.AntagSelection, LogImpact.Medium, $"{ToPrettyString(uid)} was purified from Blood Cult by holy water.");
        RemComp<BloodCultistComponent>(uid);
        RaiseLocalEvent(uid, new MoodEffectEvent("BloodCultPurified"));
    }
}
