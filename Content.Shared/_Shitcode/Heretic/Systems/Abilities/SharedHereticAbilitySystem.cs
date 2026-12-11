// SPDX-FileCopyrightText: 2026 Space Station 14 Contributors
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Goobstation.Common.Religion;
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared._Goobstation.Heretic.Systems;
using Content.Shared._Goobstation.Wizard.FadingTimedDespawn;
using Content.Shared._Goobstation.Wizard.SanguineStrike;
using Content.Shared._Reserve.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Cosmos;
using Content.Shared._Reserve.Heretic.Components.StatusEffects;
using Content.Shared._Reserve.Heretic.Systems;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Shitmed.Body;
using Content.Shared._Shitmed.Damage;
using Content.Shared._Shitmed.Medical.Surgery.Consciousness;
using Content.Shared._Shitmed.Medical.Surgery.Consciousness.Components;
using Content.Shared._Shitmed.Medical.Surgery.Consciousness.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Pain.Components;
using Content.Shared._Shitmed.Medical.Surgery.Pain.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Components;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Systems;
using Content.Shared._Shitmed.Targeting;
using Content.Shared._Starlight.CollectiveMind;
using Content.Shared.Actions;
using Content.Shared.Actions.Events;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Chemistry.Components.SolutionManager;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Cuffs;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Emp;
using Content.Shared.Ensnaring;
using Content.Shared.Examine;
using Content.Shared.Flash;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Heretic;
using Content.Shared.Heretic.Prototypes;
using Content.Shared.Jaunt;
using Content.Shared.Magic.Events;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Pulling.Systems;
using Content.Shared.Popups;
using Content.Shared.Projectiles;
using Content.Shared.Roles;
using Content.Shared.Standing;
using Content.Shared.StatusEffect;
using Content.Shared.Store.Components;
using Content.Shared.Stunnable;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Map;
using Robust.Shared.Network;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Shared._Shitcode.Heretic.Systems.Abilities;

public abstract partial class SharedHereticAbilitySystem : EntitySystem
{
    [Dependency] private readonly ITileDefinitionManager _tileDefinitionManager = default!;
    [Dependency] private readonly INetManager _net = default!;

    [Dependency] protected readonly IRobustRandom Random = default!; // Reserve: Trauma heretic
    [Dependency] protected readonly IGameTiming Timing = default!;
    [Dependency] protected readonly SharedDoAfterSystem DoAfter = default!;
    [Dependency] protected readonly EntityLookupSystem Lookup = default!;
    [Dependency] protected readonly StatusEffectsSystem Status = default!;
    [Dependency] protected readonly StatusEffectNew.StatusEffectsSystem StatusNew = default!; // Reserve: protected
    [Dependency] protected readonly SharedVoidCurseSystem Voidcurse = default!;
    [Dependency] protected readonly SharedHereticSystem Heretic = default!;
    [Dependency] protected readonly ExamineSystemShared Examine = default!; // Reserve: protected

    [Dependency] private readonly SharedProjectileSystem _projectile = default!;
    [Dependency] private readonly SharedHandsSystem _hands = default!;
    [Dependency] private readonly StandingStateSystem _standing = default!;
    [Dependency] private readonly SharedMapSystem _map = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly ThrowingSystem _throw = default!;
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;
    [Dependency] private readonly SharedGunSystem _gun = default!;
    [Dependency] private readonly SharedStarMarkSystem _starMark = default!;
    [Dependency] private readonly SharedActionsSystem _actions = default!;
    [Dependency] private readonly PullingSystem _pulling = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedStunSystem _stun = default!;
    [Dependency] private readonly SharedEyeSystem _eye = default!;
    [Dependency] private readonly DamageableSystem _dmg = default!;
    [Dependency] private readonly WoundSystem _wound = default!;
    [Dependency] private readonly TraumaSystem _trauma = default!;
    [Dependency] private readonly PainSystem _pain = default!;
    [Dependency] private readonly ConsciousnessSystem _consciousness = default!;
    [Dependency] private readonly MobThresholdSystem _mobThreshold = default!;
    [Dependency] private readonly SharedBodySystem _body = default!;
    [Dependency] private readonly SharedBloodstreamSystem _blood = default!;
    [Dependency] private readonly SharedSolutionContainerSystem _solution = default!;
    // Reserve start: Trauma heretic dependencies
    [Dependency] private readonly SharedEmpSystem _emp = default!;
    [Dependency] private readonly SharedMindSystem _mind = default!;
    [Dependency] private readonly SharedCuffableSystem _cuffs = default!;
    [Dependency] private readonly SharedEnsnareableSystem _snare = default!;
    [Dependency] private readonly SharedMansusGraspSystem _grasp = default!;
    [Dependency] private readonly TouchSpellSystem _touchSpell = default!;
    [Dependency] private readonly SharedGhoulSystem _ghoul = default!;
    [Dependency] private readonly SharedFadingTimedDespawnSystem _fadeDespawn = default!;
    [Dependency] private readonly SharedSanguineStrikeSystem _lifesteal = default!;
    [Dependency] private readonly SharedContainerSystem _container = default!;
    [Dependency] private readonly SharedFlashSystem _flash = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;

    private EntityQuery<GhoulComponent> _ghoulQuery;

    private CompName _graspName;

    public static ProtoId<CollectiveMindPrototype> MansusLinkMind = "MansusLink";
    // Reserve end

    [Dependency] protected readonly SharedPopupSystem Popup = default!;

    public static readonly DamageSpecifier AllDamage = new(); // Reserve: dynamic DamageType cache

    public override void Initialize()
    {
        base.Initialize();

        // Reserve start: Trauma heretic initialization
        _graspName = Factory.CompName<MansusGraspComponent>();
        _ghoulQuery = GetEntityQuery<GhoulComponent>();
        _bloodQuery = GetEntityQuery<BloodstreamComponent>();

        SubscribeBlade();

        CacheDamageTypes();
        // Reserve end
    }

    // Reserve start: Trauma heretic ability handlers
    [SubscribeLocalEvent]
    private void OnStore(EventHereticOpenStore args)
    {
        if (!TryUseAbility(args))
            return;

        if (!Heretic.TryGetHereticComponent(args.Performer, out _, out var ent) ||
            Heretic.GetHereticStore(ent) is not { } store)
            return;

        ToggleHereticStore(args.Performer, store);
    }

    protected virtual void ToggleHereticStore(EntityUid performer, Entity<StoreComponent> store) { }

    [SubscribeLocalEvent]
    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (args.WasModified<DamageTypePrototype>())
            CacheDamageTypes();
    }

    private void CacheDamageTypes()
    {
        var damage = new Dictionary<string, FixedPoint2>(); // Reserve: dynamic DamageType cache
        foreach (var type in _proto.EnumeratePrototypes<DamageTypePrototype>())
        {
            damage[type.ID] = 1;
        }
        AllDamage.DamageDict = damage;
    }

    [SubscribeLocalEvent]
    private void OnBeforeTouchSpell(Entity<MindContainerComponent> ent, ref BeforeTouchSpellAbilityUsedEvent args)
    {
        if (!TryUseAbility(args.Args, false))
        {
            args.Cancelled = true;
            return;
        }

        if (!_proto.Index(args.Args.TouchSpell).HasComp(_graspName))
            return;

        if (!Heretic.TryGetHereticComponent(ent.AsNullable(), out var heretic, out var mind))
            return;

        args.TouchSpell = GetMansusGraspProto((mind, heretic));
    }

    private EntProtoId GetMansusGraspProto(Entity<HereticComponent> ent)
    {
        if (ent.Comp.PathStage < 2)
            return ent.Comp.MansusGraspProto;

        var pathSpecific = ent.Comp.MansusGraspProto + ent.Comp.CurrentPath;
        return _proto.HasIndex(pathSpecific) ? pathSpecific : ent.Comp.MansusGraspProto;
    }

    [SubscribeLocalEvent]
    private void OnActionAttempt(Entity<HereticActionComponent> ent, ref ActionAttemptEvent args)
    {
        if (StatusNew.HasEffectComp<BlockHereticActionsStatusEffectComponent>(args.User))
            args.Cancelled = true;
    }
    // Reserve end

    protected List<Entity<MobStateComponent>> GetNearbyPeople(EntityUid ent,
        float range,
        HereticPath? path, // Reserve: HereticPath?
        EntityCoordinates? coords = null,
        bool checkNullRod = true)
    {
        var list = new List<Entity<MobStateComponent>>();
        var lookup = Lookup.GetEntitiesInRange<MobStateComponent>(coords ?? Transform(ent).Coordinates, range);

        foreach (var look in lookup)
        {
            // ignore ghouls and heretics with the same path, affect everyone else
            // Reserve start: use _ghoulQuery
            if (_ghoulQuery.HasComp(look) || Heretic.TryGetHereticComponent(look.Owner, out var th, out _) && th.CurrentPath == path)
                continue;
            // Reserve end

            if (checkNullRod)
            {
                var ev = new BeforeCastTouchSpellEvent(look, false);
                RaiseLocalEvent(look, ev, true); // Reserve: Trauma heretic
                if (ev.Cancelled)
                    continue;
            }

            list.Add(look);
        }

        return list;
    }

    public bool TryUseAbility(BaseActionEvent args, bool handle = true)
    {
        if (args.Handled)
            return false;
        var ev = new BeforeCastSpellEvent(args.Performer);
        RaiseLocalEvent(args.Action, ref ev);
        var result = !ev.Cancelled;
        if (result && handle)
            args.Handled = true;
        return result;
    }

    // Reserve start: jaunt magic block and attempt event
    [SubscribeLocalEvent]
    private void OnJauntMagicAttempt(Entity<JauntComponent> ent, ref HereticMagicCastAttemptEvent args)
    {
        args.Cancelled = true;
    }

    [SubscribeLocalEvent]
    private void OnBeforeCast(Entity<HereticActionComponent> ent, ref BeforeCastSpellEvent args)
    {
        var attemptEv = new HereticMagicCastAttemptEvent(args.Performer, ent);
        RaiseLocalEvent(args.Performer, ref attemptEv);
        if (attemptEv.Cancelled)
        {
            args.Cancelled = true;
            return;
        }
    // Reserve end

        if (HasComp<GhoulComponent>(args.Performer) ||
            HasComp<StarGazerComponent>(args.Performer)) // Reserve: StarGazerComponent namespace
            return;

        if (!Heretic.TryGetHereticComponent(args.Performer, out var heretic, out _))
        {
            args.Cancelled = true;
            return;
        }

        if (!ent.Comp.RequireMagicItem || heretic.Ascended)
            return;

        var ev = new CheckMagicItemEvent();
        RaiseLocalEvent(args.Performer, ev);

        if (ev.Handled)
            return;

        // Almost all of the abilites are serverside anyway
        if (_net.IsServer)
            Popup.PopupEntity(Loc.GetString("heretic-ability-fail-magicitem"), args.Performer, args.Performer);

        args.Cancelled = true;
    }

    private EntityUid? GetTouchSpell<TEvent, TComp>(EntityUid ent, ref TEvent args)
        where TEvent : InstantActionEvent, ITouchSpellEvent
        where TComp : Component
    {
        if (!TryUseAbility(args, false))
            return null;

        if (!TryComp(ent, out HandsComponent? hands) || hands.Hands.Count < 1)
            return null;

        args.Handled = true;

        var hasComp = false;

        foreach (var held in _hands.EnumerateHeld((ent, hands)))
        {
            if (!HasComp<TComp>(held))
                continue;

            hasComp = true;
            PredictedQueueDel(held);
        }

        if (hasComp || !_hands.TryGetEmptyHand((ent, hands), out var emptyHand))
            return null;

        var touch = PredictedSpawnAtPosition(args.TouchSpell, Transform(ent).Coordinates);

        if (_hands.TryPickup(ent, touch, emptyHand, animate: false, handsComp: hands))
            return touch;

        PredictedQueueDel(touch);
        return null;
    }

    protected EntityUid ShootProjectileSpell(EntityUid performer,
        EntityCoordinates coords,
        EntProtoId toSpawn,
        float speed,
        EntityUid? target)
    {
        var xform = Transform(performer);
        var fromCoords = xform.Coordinates;
        var toCoords = coords;

        var fromMap = _transform.ToMapCoordinates(fromCoords);
        var spawnCoords = _map.TryFindGridAt(fromMap, out var gridUid, out _)
            ? _transform.WithEntityId(fromCoords, gridUid)
            : new(_map.GetMap(fromMap.MapId), fromMap.Position);

        var userVelocity = _physics.GetMapLinearVelocity(spawnCoords);

        var projectile = PredictedSpawnAtPosition(toSpawn, spawnCoords);
        var direction = _transform.ToMapCoordinates(toCoords).Position -
                        _transform.ToMapCoordinates(spawnCoords).Position;
        _gun.ShootProjectile(projectile, direction, userVelocity, performer, performer, speed);

        if (target != null)
            _gun.SetTarget(projectile, target.Value, out _);

        return projectile;
    }

    /// <summary>
    /// Heals everything imaginable
    /// </summary>
    /// <param name="uid">Entity to heal</param>
    /// <param name="toHeal">how much to heal, null = full heal</param>
    /// <param name="boneHeal">how much to heal bones, null = full heal</param>
    /// <param name="painHeal">how much to heal pain, null = full heal</param>
    /// <param name="woundHeal">how much to heal wounds, null = full heal</param>
    /// <param name="bloodHeal">how much to restore blood, null = fully restore</param>
    /// <param name="bleedHeal">how much to heal bleeding, null = full heal</param>
    public void IHateWoundMed(Entity<DamageableComponent?, BodyComponent?, ConsciousnessComponent?> uid,
        DamageSpecifier? toHeal,
        FixedPoint2? boneHeal,
        FixedPoint2? painHeal,
        FixedPoint2? woundHeal,
        FixedPoint2? bloodHeal,
        FixedPoint2? bleedHeal)
    {
        if (!Resolve(uid, ref uid.Comp1, false))
            return;

        if (toHeal != null)
        {
            _dmg.ChangeDamage(uid,
                toHeal,
                true,
                false,
                targetPart: TargetBodyPart.All,
                splitDamage: SplitDamageBehavior.SplitEnsureAll);
        }
        else
        {
            TryComp<MobThresholdsComponent>(uid, out var thresholds);
            // do this so that the state changes when we set the damage
            _mobThreshold.SetAllowRevives(uid, true, thresholds);
            _dmg.SetAllDamage(uid, 0);
            _mobThreshold.SetAllowRevives(uid, false, thresholds);
        }

        if (Resolve(uid, ref uid.Comp2, false) && uid.Comp2.BodyType == BodyType.Complex && (boneHeal != FixedPoint2.Zero || woundHeal != FixedPoint2.Zero))
        {
            if (_body.TryGetRootPart(uid, out var rootPart, uid.Comp2))
            {
                foreach (var woundable in _wound.GetAllWoundableChildren(rootPart.Value))
                {
                    if (woundHeal != FixedPoint2.Zero)
                    {
                        _wound.TryHaltAllBleeding(woundable.Owner, woundable.Comp, true);
                        if (woundHeal == null)
                            _wound.ForceHealWoundsOnWoundable(woundable.Owner, out _, null, woundable.Comp);
                        else
                            _wound.TryHealWoundsOnWoundable(woundable.Owner, -woundHeal.Value, out _, woundable.Comp, null, true, true);
                    }

                    if (boneHeal == FixedPoint2.Zero)
                        continue;

                    if (woundable.Comp.Bone.ContainedEntities.FirstOrNull() is not { } bone ||
                        !TryComp(bone, out BoneComponent? boneComp))
                        continue;

                    if (boneHeal != null)
                        _trauma.ApplyDamageToBone(bone, boneHeal.Value, boneComp);
                    else
                        _trauma.SetBoneIntegrity(bone, boneComp.IntegrityCap, boneComp);
                }
            }
        }

        if (painHeal != FixedPoint2.Zero && Resolve(uid, ref uid.Comp3, false))
        {
            if (uid.Comp3.NerveSystem != default)
            {
                foreach (var painModifier in uid.Comp3.NerveSystem.Comp.Modifiers)
                {
                    if (painHeal != null && painModifier.Value.Change > -painHeal.Value)
                    {
                        // This reduces pain maybe, who the hell knows
                        _pain.TryChangePainModifier(uid.Comp3.NerveSystem.Owner,
                            painModifier.Key.Item1,
                            painModifier.Key.Item2,
                            painModifier.Value.Change + painHeal.Value,
                            uid.Comp3.NerveSystem.Comp);
                        continue;
                    }

                    _pain.TryRemovePainModifier(uid.Comp3.NerveSystem.Owner,
                        painModifier.Key.Item1,
                        painModifier.Key.Item2,
                        uid.Comp3.NerveSystem.Comp);
                }

                foreach (var painMultiplier in uid.Comp3.NerveSystem.Comp.Multipliers)
                {
                    // Uhh... just fucking remove it, who cares
                    _pain.TryRemovePainMultiplier(uid.Comp3.NerveSystem.Owner,
                        painMultiplier.Key,
                        uid.Comp3.NerveSystem.Comp);
                }

                foreach (var nerveEnt in uid.Comp3.NerveSystem.Comp.Nerves)
                {
                    if (!TryComp<NerveComponent>(nerveEnt, out var nerve))
                        continue;

                    foreach (var painFeelsModifier in nerve.PainFeelingModifiers)
                    {
                        // Idk what it does, just remove it
                        _pain.TryRemovePainFeelsModifier(painFeelsModifier.Key.Item1,
                            painFeelsModifier.Key.Item2,
                            nerveEnt,
                            nerve);
                    }
                }
            }

            foreach (var multiplier in
                     uid.Comp3.Multipliers.Where(multiplier => multiplier.Value.Type == ConsciousnessModType.Pain))
            {
                // Wtf is consciousness???
                _consciousness.RemoveConsciousnessMultiplier(uid,
                    multiplier.Key.Item1,
                    multiplier.Key.Item2,
                    uid.Comp3);
            }

            foreach (var modifier in
                     uid.Comp3.Modifiers.Where(modifier => modifier.Value.Type == ConsciousnessModType.Pain))
            {
                // Read this method name
                _consciousness.RemoveConsciousnessModifier(uid, modifier.Key.Item1, modifier.Key.Item2, uid.Comp3);
            }
        }

        if (bleedHeal == FixedPoint2.Zero && bloodHeal == FixedPoint2.Zero ||
            !TryComp(uid, out BloodstreamComponent? blood))
            return;

        if (bleedHeal != FixedPoint2.Zero && blood.BleedAmount > 0f)
        {
            if (bleedHeal == null)
                _blood.TryModifyBleedAmount((uid, blood), -blood.BleedAmount);
            else
                _blood.TryModifyBleedAmount((uid, blood), bleedHeal.Value.Float());
        }

        if (bloodHeal == FixedPoint2.Zero || !TryComp(uid, out SolutionContainerManagerComponent? sol) ||
            !_solution.ResolveSolution((uid, sol), blood.BloodSolutionName, ref blood.BloodSolution) ||
            blood.BloodSolution.Value.Comp.Solution.Volume >= blood.BloodReferenceSolution.Volume)
            return;

        if (bloodHeal == null)
        {
            _blood.TryModifyBloodLevel((uid, blood),
                blood.BloodReferenceSolution.Volume - blood.BloodSolution.Value.Comp.Solution.Volume);
        }
        else
        {
            _blood.TryModifyBloodLevel((uid, blood),
                FixedPoint2.Min(bloodHeal.Value,
                    blood.BloodReferenceSolution.Volume - blood.BloodSolution.Value.Comp.Solution.Volume));
        }
    }

    // Reserve start: Trauma 4-arg IHateWoundMed overload
    public void IHateWoundMed(Entity<DamageableComponent?, BodyComponent?> uid,
        DamageSpecifier? toHeal,
        FixedPoint2? bloodHeal,
        FixedPoint2? bleedHeal,
        FixedPoint2? boneHeal)
    {
        var painHeal = boneHeal == FixedPoint2.Zero && bloodHeal == FixedPoint2.Zero && bleedHeal == FixedPoint2.Zero
            ? FixedPoint2.Zero
            : (FixedPoint2?) null;

        IHateWoundMed((uid.Owner, uid.Comp1, uid.Comp2, null),
            toHeal,
            boneHeal,
            painHeal,
            FixedPoint2.Zero,
            bloodHeal,
            bleedHeal);
    }
    // Reserve end

    public virtual void InvokeTouchSpell<T>(Entity<T> ent, EntityUid user) where T : Component, ITouchSpell
    {
        _audio.PlayPredicted(ent.Comp.Sound, user, user);
    }

    // Reserve start: virtual teleportation bridges for Goobstation.Shared/Server
    public virtual bool CanTeleport(EntityUid user) => true;

    public virtual void TeleportEntity(EntityUid user, EntityCoordinates coords, SoundSpecifier? sound = null, EntityUid? source = null, bool force = false) { }

    public virtual void RandomTeleportEntity(EntityUid user, EntityUid blade, bool sound = true) { }

    public virtual bool HasRandomTeleport(EntityUid blade) => false;
    // Reserve end

    protected virtual void SpeakAbility(EntityUid ent, HereticActionComponent args) { }
}
