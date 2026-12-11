// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Shitmed.Targeting;
using Content.Server.GameTicking.Rules;
using Content.Server._Reserve.Heretic.Components;
using Content.Server._Reserve.Heretic.Systems;
using Content.Server._Reserve.Heretic.Systems.PathSpecific;
using Content.Server.Heretic.Components;
using Content.Server.Heretic.Components.PathSpecific;
using Content.Server.Heretic.EntitySystems;
using Content.Server.Heretic.EntitySystems.PathSpecific;
using Content.Shared.Heretic;
using Content.Shared.Actions.Components;
using Content.Shared.Actions.Events;
using Content.Shared.Atmos.Components;
using Content.Shared.Mobs;
using Content.Shared._Reserve.Heretic.Components.PathSpecific;
using Content.Shared._Reserve.Heretic.Components.Side;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Ash;
using Content.Shared._Reserve.Heretic.Events;
using Robust.Server.GameObjects;

using Robust.Shared.Prototypes;

namespace Content.Server.Heretic.Abilities;

public sealed partial class HereticAbilitySystem
{
/* Reserve: removed
    [Dependency] private readonly MapSystem _map = default!;
    [Dependency] private readonly TransformSystem _xform = default!;
*/
    // Reserve start: Trauma heretic
    [Dependency] private MapSystem _map = default!;
    [Dependency] private TransformSystem _xform = default!;
    [Dependency] private EntityQuery<FlammableComponent> _flamQuery = default!;
    // Reserve end

/* Reserve: removed
    protected override void SubscribeAsh()
*/
    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnRebirthPerformed(Entity<NightwatcherRebirthActionComponent> ent, ref ActionPerformedEvent args)
    // Reserve end
    {
/* Reserve: removed
        base.SubscribeAsh();
*/
        // Reserve start: Trauma heretic
        if (ent.Comp.LastTargets == 0 || !TryComp(ent, out ActionComponent? action) || action.Cooldown is not { } cd)
            return;
        // Reserve end

/* Reserve: removed
        SubscribeLocalEvent<EventHereticAshenShift>(OnJaunt);
        SubscribeLocalEvent<EventHereticNightwatcherRebirth>(OnNWRebirth);
        SubscribeLocalEvent<EventHereticFlames>(OnFlames);
        SubscribeLocalEvent<EventHereticCascade>(OnCascade);
*/
        // Reserve start: Trauma heretic
        var total = cd.End - cd.Start;
        if (total <= ent.Comp.MinCooldown)
            return;

        var newCd = total - ent.Comp.LastTargets * ent.Comp.CooldownReductionPerVictim;
        if (newCd < ent.Comp.MinCooldown)
            newCd = ent.Comp.MinCooldown;

        _actions.SetCooldown((ent, action), newCd);
        ent.Comp.LastTargets = 0;
        // Reserve end
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnJaunt(EventHereticAshenShift args)
    {
        if (!TryUseAbility(args))
            return;

/* Reserve: removed
        Spawn("PolymorphAshJauntAnimation", Transform(args.Performer).Coordinates);
        _poly.PolymorphEntity(args.Performer, args.Jaunt);
*/
        // Reserve start: Trauma heretic
        var jaunt = Heretic.TryGetHereticComponent(args.Performer, out var heretic, out _) &&
                    heretic.CurrentPath == HereticPath.Ash && IsAshSpellEmpowered(args.Performer)
            ? args.JauntEmpowered
            : args.Jaunt;

        if (_poly.PolymorphEntity(args.Performer, jaunt) is { } uid)
            Spawn(args.Effect, Transform(uid).Coordinates);
        // Reserve end
    }

/* Reserve: removed

*/
    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnNWRebirth(EventHereticNightwatcherRebirth args)
    {
        // Reserve start: Trauma heretic
        if (!TryComp(args.Action, out NightwatcherRebirthActionComponent? nwAction))
            return;

        // Can cast this in soft crit
        if (_mobstate.IsDead(args.Performer) || _mobstate.IsHardCritical(args.Performer))
            return;

        nwAction.LastTargets = 0;

        // Reserve end
        if (!TryUseAbility(args))
            return;

        Heretic.TryGetHereticComponent(args.Performer, out var heretic, out _);

/* Reserve: removed
        if (heretic is not { Ascended: true, CurrentPath: "Ash" })
            _flammable.Extinguish(args.Performer);
*/
        // Reserve start: Trauma heretic
        var multiplier = heretic?.CurrentPath is HereticPath.Ash && IsAshSpellEmpowered(args.Performer)
            ? args.EmpoweredMultiplier
            : 1f;
        // Reserve end

/* Reserve: removed
        var lookup = GetNearbyPeople(args.Performer, args.Range, heretic?.CurrentPath ?? "Ash");
*/
        var lookup = GetNearbyPeople(args.Performer, args.Range, heretic?.CurrentPath ?? HereticPath.Ash); // Reserve: Trauma heretic
        var toHeal = 0f;

/* Reserve: removed
        foreach (var look in lookup)
*/
        foreach (var (look, mobstate) in lookup) // Reserve: Trauma heretic
        {
/* Reserve: removed
            if (!TryComp<FlammableComponent>(look, out var flam) || !flam.OnFire ||
                !TryComp<MobStateComponent>(look, out var mobstate) || mobstate.CurrentState == MobState.Dead)
*/
            if (mobstate.CurrentState == MobState.Dead) // Reserve: Trauma heretic
                continue;

/* Reserve: removed
            if (mobstate.CurrentState is MobState.SoftCritical or MobState.HardCritical) // Reserve edit: Soft Crit port
*/
            // Reserve start: Trauma heretic
            if (!_flamQuery.TryComp(look, out var flam) || !flam.OnFire)
                continue;

            if (mobstate.CurrentState == MobState.Critical)
            // Reserve end
                _mobstate.ChangeMobState(look, MobState.Dead, mobstate);

            toHeal += args.HealAmount;
            nwAction.LastTargets++; // Reserve: Trauma heretic

/* Reserve: removed
            _flammable.AdjustFireStacks(look, args.FireStacks, flam, true, args.FireProtectionPenetration);
            _dmg.TryChangeDamage(look.Owner,
                args.Damage * _body.GetVitalBodyPartRatio(look),
                true,
                targetPart: TargetBodyPart.All,
                splitDamage: SplitDamageBehavior.SplitEnsureAll);
*/
            // Reserve start: Trauma heretic
            _flammable.Extinguish(look, flam);
            _dmg.ChangeDamage(look, args.Damage * multiplier, targetPart: TargetBodyPart.Vital);
            // Reserve end
        }

// Reserve start: Trauma heretic

        var coords = _transform.GetMapCoordinates(args.Performer);
        var effect = Spawn(args.Effect, coords);
        if (TryComp(effect, out AreaGraspEffectComponent? grasp))
        {
            grasp.SpawnTime = Timing.CurTime;
            Dirty(effect, grasp);
        }

        _flammable.Extinguish(args.Performer);

// Reserve end

        if (toHeal >= 0)
            return;

/* Reserve: removed
        // heals everything by base + power for each burning target
*/
        _stam.TryTakeStamina(args.Performer, toHeal);
/* Reserve: removed
        IHateWoundMed(args.Performer, AllDamage * toHeal, toHeal, toHeal, toHeal, 0, 0);
*/
        IHateWoundMed(args.Performer, AllDamage * multiplier * toHeal, 0, 0, 0); // Reserve: Trauma heretic
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnFlames(EventHereticFlames args)
    {
        if (!TryUseAbility(args))
            return;

        EnsureComp<HereticFlamesComponent>(args.Performer);
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnCascade(EventHereticCascade args)
    {
        if (!Transform(args.Performer).GridUid.HasValue || !TryUseAbility(args))
            return;

/* Reserve: removed
        CombustArea(args.Performer, 9, false);
*/
        Spawn(args.CascadeEnt, _xform.GetMapCoordinates(args.Performer)); // Reserve: Trauma heretic
    }
/* Reserve: removed

    #region Helper methods

    private static readonly EntProtoId FirePrototype = "HereticFireAA";

    public async Task CombustArea(EntityUid ent, int range = 1, bool hollow = true)
    {
        // we need this beacon in order for damage box to not break apart
        var beacon = Spawn(null, _xform.GetMapCoordinates((EntityUid) ent));

        for (int i = 0; i <= range; i++)
        {
            SpawnFireBox(beacon, range: i, hollow);
            await Task.Delay((int) 500f);
        }

        EntityManager.DeleteEntity(beacon); // cleanup
    }

    public void SpawnFireBox(EntityUid relative, int range = 0, bool hollow = true)
    {
        if (range == 0)
        {
            Spawn(FirePrototype, Transform(relative).Coordinates);
            return;
        }

        var xform = Transform(relative);

        if (!TryComp<MapGridComponent>(xform.GridUid, out var grid))
            return;

        var gridEnt = ((EntityUid) xform.GridUid, grid);

        // get tile position of our entity
        if (!_xform.TryGetGridTilePosition(relative, out var tilePos))
            return;

        // make a box
        var pos = _map.TileCenterToVector(gridEnt, tilePos);
        var confines = new Box2(pos, pos).Enlarged(range);
        var box = _map.GetLocalTilesIntersecting(relative, grid, confines).ToList();

        // hollow it out if necessary
        if (hollow)
        {
            var confinesS = new Box2(pos, pos).Enlarged(Math.Max(range - 1, 0));
            var boxS = _map.GetLocalTilesIntersecting(relative, grid, confinesS).ToList();
            box = box.Where(b => !boxS.Contains(b)).ToList();
        }

        // fill the box
        foreach (var tile in box)
        {
            Spawn(FirePrototype, _map.GridTileToWorld((EntityUid) xform.GridUid, grid, tile.GridIndices));
        }
    }

    #endregion
*/
}
