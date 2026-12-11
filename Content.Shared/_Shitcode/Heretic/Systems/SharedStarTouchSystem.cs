using Content.Shared.Heretic.Prototypes;
using Content.Shared._Reserve.Heretic.Systems;
using Content.Goobstation.Common.BlockTeleport;
using Content.Goobstation.Common.Physics;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Cosmos;
using Content.Shared._Reserve.Heretic.Components.StatusEffects;
using Content.Shared._Reserve.Physics;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Shitcode.Heretic.Systems.Abilities;
using Content.Shared.Bed.Sleep;
using Content.Shared.Heretic;
using Content.Shared.Interaction.Events;
using Content.Shared.Mobs.Components;
using Content.Shared.StatusEffectNew;
using Content.Shared.StatusEffectNew.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Shared._Shitcode.Heretic.Systems;

public sealed partial class SharedStarTouchSystem : EntitySystem // Reserve: Trauma heretic
{
    [Dependency] private IGameTiming _timing = default!; // Reserve: Trauma heretic

    // Reserve start: Trauma heretic
    [Dependency] private SharedComplexJointVisualsSystem _joint = default!;
    [Dependency] private SharedStarMarkSystem _starMark = default!;
    [Dependency] private StatusEffectsSystem _status = default!;
    [Dependency] private SharedStarGazerSystem _starGazer = default!;
    [Dependency] private SharedHereticSystem _heretic = default!;
    [Dependency] private SharedHereticAbilitySystem _ability = default!;
    [Dependency] private _Reserve.Heretic.Systems.TouchSpellSystem _touchSpell = default!;
    // Reserve end

    public static readonly EntProtoId StarTouchStatusEffect = "StatusEffectStarTouched";
    public static readonly EntProtoId DrowsinessStatusEffect = "StatusEffectDrowsiness";
    public const string StarTouchBeamDataId = "startouch";

    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void UpdateBeams(Entity<StarTouchedComponent> ent, ref ComplexJointUpdateEvent args)
    // Reserve end
    {
        // Reserve start: Trauma heretic
        if (args.UpdatedIds.ContainsKey(StarTouchBeamDataId))
            return;
        // Reserve end

        _status.TryRemoveStatusEffect(ent, StarTouchStatusEffect); // Reserve: Trauma heretic
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnUseInHand(Entity<StarTouchComponent> ent, ref UseInHandEvent args)
    {
        // Reserve start: Trauma heretic
        var user = args.User;
        if (_starGazer.ResolveStarGazer(user, out var spawned) is not { } starGazer)
        // Reserve end
            return;

        args.Handled = true;

        _touchSpell.InvokeTouchSpell(ent.Owner, user); // Reserve: Trauma heretic

        if (spawned || TerminatingOrDeleted(starGazer)) // Reserve: Trauma heretic
            return;

        // Reserve start: Trauma heretic
        var coords = Transform(starGazer).Coordinates;
        _ability.TeleportEntity(user, coords, source: user);
        // Reserve end
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnRemove(Entity<StarTouchedStatusEffectComponent> ent, ref StatusEffectRemovedEvent args)
    {
        if (_timing.ApplyingState)
            return;

        var target = args.Target;

        if (TerminatingOrDeleted(target))
            return;

        RemCompDeferred<BlockTeleportComponent>(target);
        RemCompDeferred<StarTouchedComponent>(target);
        RemCompDeferred<CosmicTrailComponent>(target);

        if (!TryComp(target, out ComplexJointVisualsComponent? joint))
            return;

        EntityUid? heretic = null;
        List<NetEntity> toRemove = new();
        foreach (var (netEnt, data) in joint.Data)
        {
            if (data.Id != StarTouchBeamDataId)
                continue;

            toRemove.Add(netEnt);

            if (!TryGetEntity(netEnt, out var entity) || TerminatingOrDeleted(entity))
                continue;

            heretic = entity;
        }

        if (toRemove.Count == joint.Data.Count)
            RemCompDeferred(target, joint);
        else if (toRemove.Count != 0)
        {
            foreach (var netEnt in toRemove)
            {
                joint.Data.Remove(netEnt);
            }

            Dirty(target, joint);
        }

        if (heretic == null || !TryComp(ent, out StatusEffectComponent? status) || status.EndEffectTime == null ||
            status.EndEffectTime > _timing.CurTime)
            return;

        // Reserve: removed
        // _pulling.StopAllPulls(target);
        var targetXform = Transform(target);
        var newCoords = Transform(heretic.Value).Coordinates;
        PredictedSpawnAtPosition(ent.Comp.CosmicCloud, targetXform.Coordinates);
        _ability.TeleportEntity(target, newCoords, force: true); // Reserve: Trauma heretic
        PredictedSpawnAtPosition(ent.Comp.CosmicCloud, newCoords);

        // Reserve start: Trauma heretic
        var delay = TimeSpan.FromMilliseconds(100);
        _status.TryUpdateStatusEffectDuration(target,
            SleepingSystem.StatusEffectForcedSleeping,
            ent.Comp.SleepTime,
            delay);
        _starMark.TryApplyStarMark(target, delay);
        // Reserve end
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnApply(Entity<StarTouchedStatusEffectComponent> ent, ref StatusEffectAppliedEvent args)
    {
        if (_timing.ApplyingState)
            return;

        EnsureComp<StarTouchedComponent>(args.Target);
    }

    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnTouchSpell(Entity<StarTouchComponent> ent, ref TouchSpellUsedEvent args)
    // Reserve end
    {
        // Reserve start: Trauma heretic
        var target = args.Target;
        var comp = ent.Comp;
        // Reserve end

        if (!TryComp(target, out MobStateComponent? mobState))
            return;

        args.Invoke = true; // Reserve: Trauma heretic

        if (!_heretic.TryGetHereticComponent(args.User, out var hereticComp, out _) ||
            _heretic.TryGetHereticComponent(target, out var th, out _) && th.CurrentPath == HereticPath.Cosmos) // Reserve: Trauma heretic
            return;
        /* Reserve: removed
        }

        if (_magic.IsTouchSpellDenied(target))
        {
            _hereticAbility.InvokeTouchSpell(ent, args.User);
            return;
        }
        */

        var range = hereticComp.Ascended ? 2 : 1;
        var xform = Transform(args.User);
        _starMark.SpawnCosmicFieldLine(xform.Coordinates,
            Angle.FromDegrees(90f).RotateDir(xform.LocalRotation.GetDir()).AsFlag(),
            -range,
            range,
            0,
            hereticComp.PassiveLevel); // Reserve: Trauma heretic

        if (!HasComp<StarMarkComponent>(target))
        {
            _starMark.TryApplyStarMark((target, mobState));
            // Reserve: removed
            // _hereticAbility.InvokeTouchSpell(ent, args.User);
            return;
        }

        _status.TryRemoveStatusEffect(target, SharedStarMarkSystem.StarMarkStatusEffect);
        _status.TryUpdateStatusEffectDuration(target, DrowsinessStatusEffect, comp.DrowsinessTime);

        // Reserve start: Trauma heretic
        if (!_status.TryUpdateStatusEffectDuration(target, StarTouchStatusEffect, out var effect, comp.Duration))
            return;

        var effectComp = EnsureComp<StarTouchedStatusEffectComponent>(effect.Value);
        effectComp.User = args.User;
        Dirty(effect.Value, effectComp);

        EnsureComp<BlockTeleportComponent>(target);
        var data = new ComplexJointVisualsData(StarTouchBeamDataId, comp.BeamSprite)
        // Reserve end
        {
            // Reserve start: Trauma heretic
            ShouldCollide = false,
            ReverseBeam = true,
        };
        _joint.CreateJoint(args.User, target, data);
        var trail = EnsureComp<CosmicTrailComponent>(target);
        trail.CosmicFieldLifetime = comp.CosmicFieldLifetime;
        trail.Strength = hereticComp.PassiveLevel;
            // Reserve end
    }
}
