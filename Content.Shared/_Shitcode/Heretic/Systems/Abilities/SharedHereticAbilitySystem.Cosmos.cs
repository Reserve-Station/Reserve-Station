using Content.Shared._Goobstation.Wizard.FadingTimedDespawn;
using Content.Shared._Goobstation.Wizard;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared.Coordinates.Helpers;
using Content.Shared.Heretic;
using Content.Shared.Projectiles;
using Robust.Shared.Map;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Cosmos;

namespace Content.Shared._Shitcode.Heretic.Systems.Abilities;

public abstract partial class SharedHereticAbilitySystem
{
    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnExpansion(EventHereticCosmicExpansion args)
    {
        if (!TryUseAbility(args))
            return;

        var ent = args.Performer;

        var coords = Transform(ent).Coordinates;

        Heretic.TryGetHereticComponent(ent, out var heretic, out _);
        var strength = heretic is { CurrentPath: HereticPath.Cosmos } ? heretic.PassiveLevel : 3; // Reserve: Trauma heretic

        _starMark.ApplyStarMarkInRange(coords, ent, args.Range);
        _starMark.SpawnCosmicFields(coords, 2, strength, true); // Reserve: Trauma heretic

        PredictedSpawnAtPosition(args.Effect, coords);

        if (heretic is { Ascended: true, CurrentPath: HereticPath.Cosmos }) // Reserve: Trauma heretic
        {
            _starMark.SpawnCosmicFieldLine(coords, DirectionFlag.North, -4, 4, 3, strength);
            _starMark.SpawnCosmicFieldLine(coords, DirectionFlag.East, -4, 4, 3, strength);
        }
    }

    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnStarBlast(Entity<StarBlastActionComponent> ent, ref EventHereticStarBlast args)
    // Reserve end
    {
        /* Reserve: removed
        if (!TryComp(args.Action, out StarBlastActionComponent? starBlast))
            return;

        */
        if (!TryUseAbility(args, false))
            return;

        var user = args.Performer; // Reserve: Trauma heretic

        // Reserve start: Trauma heretic
        Heretic.TryGetHereticComponent(user, out var heretic, out _);
        var strength = heretic is { CurrentPath: HereticPath.Cosmos } ? heretic.PassiveLevel : 3;
        // Reserve end

        if (Exists(ent.Comp.Projectile)) // Reserve: Trauma heretic
        {
            // Reserve start: Trauma heretic
            if (!CanTeleport(user)) // don't want to apply star mark if teleporting is prevented
                return;

            _actions.SetIfBiggerCooldown(args.Action.AsNullable(), ent.Comp.Cooldown);
            // Reserve end

            // Reserve start: Trauma heretic
            var newCoords = Transform(ent.Comp.Projectile).Coordinates;
            var oldCoords = Transform(user).Coordinates;
            // Reserve end

            // Reserve start: Trauma heretic
            PredictedSpawnAtPosition(ent.Comp.Effect, oldCoords);
            PullVictims(user, oldCoords, strength);
            TeleportEntity(user, newCoords, ent.Comp.Sound, user);
            PredictedSpawnAtPosition(ent.Comp.Effect, newCoords);
            PullVictims(user, newCoords, strength);
            // Reserve end

            PredictedQueueDel(ent.Comp.Projectile); // Reserve: Trauma heretic

            // Reserve start: Trauma heretic
            ent.Comp.Projectile = EntityUid.Invalid;
            Dirty(ent);
            // Reserve end

            // Don't do args.Handled = true because it resets cooldown

            if (_net.IsServer)
                RaiseNetworkEvent(new StopTargetingEvent(), user); // Reserve: Trauma heretic

            return;
        }

        if (!args.Target.IsValid(EntityManager))
            return;

        args.Handled = true;

        ent.Comp.Projectile = ShootProjectileSpell(args.Performer, // Reserve: Trauma heretic
            args.Target,
            args.Projectile,
            args.ProjectileSpeed,
            args.Entity);
        // Reserve start: Trauma heretic
        EnsureComp<CosmicTrailComponent>(ent.Comp.Projectile).Strength = strength;
        EnsureComp<StarBlastComponent>(ent.Comp.Projectile).Action = args.Action;
        Dirty(ent);
        // Reserve end
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnEntityTerminating(Entity<StarBlastComponent> ent, ref EntityTerminatingEvent args)
    {
        if (ent.Comp.Action == EntityUid.Invalid || TerminatingOrDeleted(ent.Comp.Action) ||
            !TryComp(ent.Comp.Action, out StarBlastActionComponent? action))
            return;

        action.Projectile = EntityUid.Invalid;
        Dirty(ent.Comp.Action, action);
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnHit(Entity<StarBlastComponent> ent, ref ProjectileHitEvent args)
    {
        var coords = Transform(ent).Coordinates;
        _starMark.ApplyStarMarkInRange(coords, args.Shooter, ent.Comp.StarMarkRadius);

        _stun.KnockdownOrStun(args.Target, ent.Comp.KnockdownTime); // Reserve: Trauma heretic
    }

    private void PullVictims(EntityUid user, EntityCoordinates coords, int strength)
    {
        foreach (var mob in GetNearbyPeople(user, 2f, HereticPath.Cosmos, coords)) // Reserve: Trauma heretic
        {
            if (_starMark.TryApplyStarMark(mob.AsNullable()))
                _throw.TryThrow(mob, coords);
        }
        _starMark.SpawnCosmicFields(coords, 1, strength);
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnCosmicRune(EventHereticCosmicRune args)
    {
        if (!TryComp(args.Action, out HereticCosmicRuneActionComponent? runeAction))
            return;

        if (!TryUseAbility(args, false))
            return;

        var coords = Transform(args.Performer).Coordinates.SnapToGrid(EntityManager);

        // No placing runes on top of runes
        if (Lookup.GetEntitiesInRange<HereticCosmicRuneComponent>(coords, 0.4f).Count > 0)
        {
            Popup.PopupEntity(Loc.GetString("heretic-ability-fail-tile-occupied"), args.Performer, args.Performer); // Reserve: Trauma heretic
            return;
        }

        args.Handled = true;

        if (_net.IsClient)
            return;

        var firstRuneResolved = Exists(runeAction.FirstRune);
        var secondRuneResolved = Exists(runeAction.SecondRune);

        if (firstRuneResolved && secondRuneResolved)
        {
            // Reserve start: Trauma heretic fade despawn
            EnsureComp<FadingTimedDespawnComponent>(runeAction.FirstRune!.Value, out var fade);
            fade.Lifetime = 0f;
            fade.FadeOutTime = 1f;
            Dirty(runeAction.FirstRune!.Value, fade);
            // Reserve end
            var newRune = Spawn(args.Rune, coords);
            _transform.AttachToGridOrMap(newRune);
            var newRuneComp = EnsureComp<HereticCosmicRuneComponent>(newRune);
            var secondRuneComp = EnsureComp<HereticCosmicRuneComponent>(runeAction.SecondRune!.Value);
            newRuneComp.LinkedRune = runeAction.SecondRune.Value;
            secondRuneComp.LinkedRune = newRune;
            DirtyField(newRune, newRuneComp, nameof(HereticCosmicRuneComponent.LinkedRune));
            DirtyField(runeAction.SecondRune.Value, secondRuneComp, nameof(HereticCosmicRuneComponent.LinkedRune));
            runeAction.FirstRune = runeAction.SecondRune.Value;
            runeAction.SecondRune = newRune;
            return;
        }

        if (!firstRuneResolved)
        {
            var newRune = Spawn(args.Rune, coords);
            _transform.AttachToGridOrMap(newRune);
            runeAction.FirstRune = newRune;

            if (!secondRuneResolved)
                return;

            var newRuneComp = EnsureComp<HereticCosmicRuneComponent>(newRune);
            var secondRuneComp = EnsureComp<HereticCosmicRuneComponent>(runeAction.SecondRune!.Value);
            newRuneComp.LinkedRune = runeAction.SecondRune.Value;
            secondRuneComp.LinkedRune = newRune;
            DirtyField(newRune, newRuneComp, nameof(HereticCosmicRuneComponent.LinkedRune));
            DirtyField(runeAction.SecondRune.Value, secondRuneComp, nameof(HereticCosmicRuneComponent.LinkedRune));
            return;
        }


        if (!secondRuneResolved)
        {
            var newRune = Spawn(args.Rune, coords);
            _transform.AttachToGridOrMap(newRune);
            runeAction.SecondRune = newRune;

            if (!firstRuneResolved)
                return;

            var newRuneComp = EnsureComp<HereticCosmicRuneComponent>(newRune);
            var firstRuneComp = EnsureComp<HereticCosmicRuneComponent>(runeAction.FirstRune!.Value);
            newRuneComp.LinkedRune = runeAction.FirstRune.Value;
            firstRuneComp.LinkedRune = newRune;
            DirtyField(newRune, newRuneComp, nameof(HereticCosmicRuneComponent.LinkedRune));
            DirtyField(runeAction.FirstRune.Value, firstRuneComp, nameof(HereticCosmicRuneComponent.LinkedRune));
        }
    }
}
