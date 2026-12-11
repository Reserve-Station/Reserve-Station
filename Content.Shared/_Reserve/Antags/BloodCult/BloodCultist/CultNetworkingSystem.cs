using Content.Shared.Antag;
using Content.Shared.Ghost;
using Robust.Shared.GameStates;
using Robust.Shared.Player;

namespace Content.Shared._Reserve.Antags.BloodCult.BloodCultist;

/// <summary>
/// Restricts networking of Blood Cultist and Leader components to cultists, ghosts, and antag-icon observers.
/// </summary>
public sealed class CultNetworkingSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BloodCultistComponent, ComponentGetStateAttemptEvent>(OnCultistGetStateAttempt);
        SubscribeLocalEvent<BloodCultistLeaderComponent, ComponentGetStateAttemptEvent>(OnLeaderGetStateAttempt);
        SubscribeLocalEvent<BloodCultDeconvertComponent, ComponentGetStateAttemptEvent>(OnDeconvertGetStateAttempt);

        SubscribeLocalEvent<BloodCultistComponent, ComponentStartup>(OnCultStateStartup);
        SubscribeLocalEvent<BloodCultistLeaderComponent, ComponentStartup>(OnCultStateStartup);
        SubscribeLocalEvent<BloodCultistLeaderComponent, ComponentShutdown>(OnCultStateShutdown);

        SubscribeLocalEvent<PlayerAttachedEvent>(OnPlayerAttached);
    }

    private void OnCultistGetStateAttempt(Entity<BloodCultistComponent> ent, ref ComponentGetStateAttemptEvent args)
    {
        args.Cancelled = !CanGetState(args.Player);
    }

    private void OnLeaderGetStateAttempt(Entity<BloodCultistLeaderComponent> ent, ref ComponentGetStateAttemptEvent args)
    {
        args.Cancelled = !CanGetState(args.Player);
    }

    private void OnDeconvertGetStateAttempt(Entity<BloodCultDeconvertComponent> ent, ref ComponentGetStateAttemptEvent args)
    {
        args.Cancelled = !CanGetState(args.Player);
    }

    private bool CanGetState(ICommonSession? player)
    {
        // Do not restrict state in replays where there is no attached entity.
        if (player?.AttachedEntity is not { } mob)
            return true;

        return HasComp<BloodCultistComponent>(mob)
               || HasComp<BloodCultistLeaderComponent>(mob)
               || HasComp<GhostComponent>(mob)
               || HasComp<ShowAntagIconsComponent>(mob);
    }

    private void OnCultStateStartup<T>(EntityUid uid, T comp, ComponentStartup args) => DirtyAllCultMembers();

    private void OnPlayerAttached(PlayerAttachedEvent args)
    {
        if (HasComp<BloodCultistComponent>(args.Entity)
            || HasComp<BloodCultistLeaderComponent>(args.Entity)
            || HasComp<GhostComponent>(args.Entity)
            || HasComp<ShowAntagIconsComponent>(args.Entity))
        {
            DirtyAllCultMembers();
        }
    }

    private void OnCultStateShutdown<T>(EntityUid uid, T comp, ComponentShutdown args) => DirtyAllCultMembers();

    public void DirtyAllCultMembers()
    {
        var cultists = AllEntityQuery<BloodCultistComponent>();
        while (cultists.MoveNext(out var ent, out var cultist))
            Dirty(ent, cultist);

        var leaders = AllEntityQuery<BloodCultistLeaderComponent>();
        while (leaders.MoveNext(out var ent, out var leader))
            Dirty(ent, leader);

        var deconverting = AllEntityQuery<BloodCultDeconvertComponent>();
        while (deconverting.MoveNext(out var ent, out var deconvert))
            Dirty(ent, deconvert);
    }
}
