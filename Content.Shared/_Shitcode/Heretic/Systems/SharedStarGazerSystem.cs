using Content.Shared._Reserve.Physics;
using System.Numerics;
using Content.Goobstation.Common.Physics;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Shitcode.Heretic.Systems.Abilities;
using Content.Shared.Coordinates;
using Content.Shared.DoAfter;
using Content.Shared.Heretic;
using Content.Shared.Interaction.Events;
using Content.Shared.Movement.Systems;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Spawners;
using Robust.Shared.Timing;
using Robust.Shared.Utility;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Content.Shared.Mind;
using Content.Shared.StatusEffectNew;
using Content.Shared.Heretic.Components;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Cosmos;
using Content.Shared.Heretic.Prototypes;

namespace Content.Shared._Shitcode.Heretic.Systems;

public abstract partial class SharedStarGazerSystem : EntitySystem // Reserve: Trauma heretic
{
    // Reserve start: Trauma heretic
    [Dependency] protected StatusEffectsSystem Status = default!;
    [Dependency] protected IGameTiming Timing = default!;
    [Dependency] protected SharedTransformSystem Xform = default!;
    // Reserve end

    // Reserve start: Trauma heretic
    [Dependency] private SharedHereticAbilitySystem _hereticAbility = default!;
    [Dependency] private SharedHereticSystem _heretic = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private MovementSpeedModifierSystem _movement = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedStarMarkSystem _starMark = default!;
    [Dependency] private SharedContinuousBeamSystem _beam = default!;
    // Reserve end

    public const string JointId = "stargaze"; // Reserve: Trauma heretic

    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnStarGazerAttackAttempt(Entity<StarGazerComponent> ent, ref AttackAttemptEvent args)
    // Reserve end
    {
        // Reserve start: Trauma heretic
        if (Status.HasStatusEffect(ent, ent.Comp.InactiveStatus))
            args.Cancel();
        // Reserve end
    }

    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnResolveStarGazer(Entity<HereticComponent> ent, ref EventHereticResolveStarGazer args)
    {
        if (!TryComp(ent, out MindComponent? mind) || mind.OwnedEntity is not { } uid)
            return;

        ResolveStarGazer(uid, out _, false);
    }

    [SubscribeLocalEvent]
    // Reserve end
    private void OnStarGazerHit(Entity<StarGazerComponent> ent, ref MeleeHitEvent args)
    {
        foreach (var uid in args.HitEntities)
        {
            _starMark.TryApplyStarMark(uid);
        }
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnStarGazeAttackAttempt(Entity<StarGazeComponent> ent, ref AttackAttemptEvent args)
    {
        args.Cancel();
    }

    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnStarGazeShutdown(Entity<StarGazeComponent> ent, ref ComponentShutdown args)
    // Reserve end
    {
        if (!TerminatingOrDeleted(ent))
            _movement.RefreshMovementSpeedModifiers(ent.Owner); // Reserve: Trauma heretic
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnStarGazeStartup(Entity<StarGazeComponent> ent, ref ComponentStartup args)
    {
        _movement.RefreshMovementSpeedModifiers(ent.Owner); // Reserve: Trauma heretic
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnRefreshMovespeed(Entity<StarGazeComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        if (ent.Comp.LifeStage < ComponentLifeStage.Stopping)
            args.ModifySpeed(ent.Comp.Slowdown.X, ent.Comp.Slowdown.Y, true);
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnStarGazeDoAfter(Entity<StarGazeComponent> ent, ref StarGazeDoAfterEvent args)
    {
        var (uid, comp) = ent;

        // Reserve start: Trauma heretic
        if (!TryComp(uid, out ReserveContinuousBeamGunComponent? gun))
            return;

        if (args.Cancelled || args.Handled || gun.ShootCoordinates is not { } coords || !coords.IsValid(EntityManager))
        // Reserve end
        {
            if (TryGetEntity(args.OrbEffect, out var orb) && Exists(orb.Value))
                PredictedQueueDel(orb.Value); // Reserve: Trauma heretic

            RemCompDeferred(uid, comp);
            return;
        }

        if (_beam.ShootLaser(uid, uid) == null) // Reserve: Trauma heretic
        {
            // Reserve start: delete orb when beam fails to start
            if (TryGetEntity(args.OrbEffect, out var orb) && Exists(orb.Value))
                PredictedQueueDel(orb.Value);
            // Reserve end

            RemCompDeferred(uid, comp);
            return;
        }

        args.Handled = true;
        /* Reserve: removed

        if (_net.IsServer)
        {
            comp.Endpoint = Spawn(null, Xform.ToCoordinates(comp.CursorPosition.Value));
            var endpoint = comp.Endpoint.Value;
            EnsureComp<LaserBeamEndpointComponent>(endpoint);
            EnsureComp<TimedDespawnComponent>(endpoint).Lifetime = comp.LaserDuration;
            var beam = EnsureComp<ComplexJointVisualsComponent>(uid);
            var data = new ComplexJointVisualsData(JointId, comp.Beam1, comp.Start1, comp.End1, Timing.CurTime)
            {
                Scale = new Vector2(comp.BeamScale),
            };
            beam.Data[GetNetEntity(endpoint)] = data;

            comp.BeamSoundEnt = _audio.PlayEntity(ent.Comp.BeamSound,
                    Filter.Empty().AddInMap(comp.CursorPosition.Value.MapId, EntityManager),
                    uid,
                    true)
                ?.Entity;
        }

        comp.StartedBlasting = true;
        Dirty(ent);
        */
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnStarGaze(Entity<StarGazerComponent> ent, ref StarGazeEvent args)
    {
        if (!_hereticAbility.TryUseAbility(args, false))
            return;

        var orbEffect = PredictedSpawnAttachedTo(args.OrbEffect, ent.Owner.ToCoordinates());

        var doArgs = new DoAfterArgs(EntityManager,
            ent,
            args.DoAfterDelay,
            new StarGazeDoAfterEvent(GetNetEntity(orbEffect)),
            ent)
        {
            BreakOnHandChange = false,
            RequireCanInteract = false,
            MultiplyDelay = false,
        };

        if (!_doAfter.TryStartDoAfter(doArgs))
        {
            PredictedQueueDel(orbEffect); // Reserve: Trauma heretic
            return;
        }

        EnsureComp<StarGazeComponent>(ent);
        _audio.PlayPredicted(args.BeamStartSound, ent, ent);

        args.Handled = true;
    }

    public Entity<StarGazerComponent>? ResolveStarGazer(Entity<CosmosPassiveComponent?> summoner,
        out bool spawned,
        bool checkAscend = true,
        EntityCoordinates? spawnCoords = null)
    {
        spawned = false;

        if (!Resolve(summoner, ref summoner.Comp, false) ||
            // Reserve start: Trauma heretic
            !_heretic.TryGetHereticComponent(summoner.Owner, out var heretic, out var mind) ||
            heretic.CurrentPath != HereticPath.Cosmos || checkAscend && !heretic.Ascended)
            // Reserve end
            return null;

        StarGazerComponent? comp;
        HereticMinionComponent? minion; // Reserve: Trauma heretic

        var starGazer = summoner.Comp.StarGazer;
        if (!Exists(starGazer))
            starGazer = heretic.Minions.FirstOrNull(x => Exists(x) && HasComp<StarGazerComponent>(x));

        if (starGazer == null)
        {
            starGazer = PredictedSpawnAtPosition(summoner.Comp.StarGazerId,
                spawnCoords ?? Transform(summoner).Coordinates);
            Xform.AttachToGridOrMap(starGazer.Value);
            comp = EnsureComp<StarGazerComponent>(starGazer.Value);
            minion = EnsureComp<HereticMinionComponent>(starGazer.Value);
            minion.MinionId = GetNetEntity(mind).Id; // Reserve: Trauma heretic
            minion.BoundHeretic = summoner;
            summoner.Comp.StarGazer = starGazer.Value;
            heretic.Minions.Add(starGazer.Value);
            Dirty(mind, heretic);
            Dirty(summoner, summoner.Comp);
            Dirty(starGazer.Value, minion);
            spawned = true;
            return (starGazer.Value, comp);
        }

        heretic.Minions.Add(starGazer.Value);
        Dirty(mind, heretic);

        comp = EnsureComp<StarGazerComponent>(starGazer.Value);

        if (EnsureComp<HereticMinionComponent>(starGazer.Value, out minion) && // Reserve: Trauma heretic
            minion.BoundHeretic == summoner.Owner)
            return (starGazer.Value, comp);

        minion.MinionId = GetNetEntity(mind).Id; // Reserve: Trauma heretic
        minion.BoundHeretic = summoner.Owner;
        Dirty(starGazer.Value, minion);

        return (starGazer.Value, comp);
    }
}
