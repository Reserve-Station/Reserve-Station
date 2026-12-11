// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Common.Religion;
using Content.Goobstation.Shared.Religion;
using Content.Server.Atmos.Components;
using Content.Server.Body.Components;
using Content.Server.Cloning;
using Content.Shared._Reserve.Antags.Vampires;
using Content.Shared._Reserve.Antags.Vampires.Components;
using Content.Shared._Reserve.Antags.Vampires.Prototypes;
using Content.Shared._Shitmed.Medical.Surgery.Consciousness.Components;
using Content.Shared.Body.Components;
using Content.Shared.Charges.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Cloning;
using Content.Shared.CombatMode.Pacification;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.DoAfter;
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Eye.Blinding.Components;
using Content.Shared.Eye.Blinding.Systems;
using Content.Shared.Humanoid;
using Content.Shared.IdentityManagement;
using Content.Shared.Interaction.Events;
using Content.Shared.Interaction;
using Content.Shared.Inventory;
using Content.Shared.Mind.Components;
using Content.Shared.Nutrition.AnimalHusbandry;
using Content.Shared.Nutrition.Components;
using Content.Shared.Physics;
using Content.Shared.Speech.Muting;
using Content.Shared.Stacks;
using Content.Shared.Stunnable;
using Content.Shared.Temperature.Components;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics.Components;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Numerics;
using Content.Shared.Popups;

namespace Content.Server._Reserve.Antags.Vampires.Systems;

public sealed partial class VampireSystem : EntitySystem
{
    [Dependency] private readonly SharedContainerSystem _container = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly InventorySystem _inventory = default!;
    [Dependency] private readonly SharedSolutionContainerSystem _solution = default!;
    [Dependency] private readonly CloningSystem _cloning = default!;

    private static readonly ProtoId<CloningSettingsPrototype> _illusionCloningSettings = "Illusion";
    private static readonly Type[] _cloneComponentsToRemove =
    [
        typeof(RespiratorComponent),
        typeof(BarotraumaComponent),
        typeof(HungerComponent),
        typeof(ThirstComponent),
        typeof(ReproductiveComponent),
        typeof(ReproductivePartnerComponent),
        typeof(TemperatureComponent),
        typeof(ConsciousnessComponent),
        typeof(PacifiedComponent),
        typeof(BloodstreamComponent),
        typeof(MindContainerComponent),
    ];
    private static readonly SoundSpecifier _biteSound = new SoundPathSpecifier("/Audio/Effects/bite.ogg");
    private static readonly SoundSpecifier _devourSound = new SoundPathSpecifier("/Audio/Effects/demon_consume.ogg");
    private readonly Dictionary<EntityUid, List<EntityUid>> _playerShadowSnares = new();

    private void InitializeAbilities()
    {
        SubscribeLocalEvent<VampireComponent, VampireToggleFangsActionEvent>(OnToggleFangs);

        SubscribeLocalEvent<VampireComponent, VampireGlareActionEvent>(OnGlare);

        SubscribeLocalEvent<VampireComponent, AfterInteractEvent>(OnAfterInteract);
        SubscribeLocalEvent<VampireComponent, BeforeInteractHandEvent>(OnBeforeInteractHand);
        SubscribeLocalEvent<VampireComponent, VampireDrinkBloodDoAfterEvent>(OnDrinkDoAfter);

        SubscribeLocalEvent<VampireDevourableComponent, UseInHandEvent>(OnUseInHand);
        SubscribeLocalEvent<VampireComponent, VampireDevourDoAfterEvent>(OnDevourDoAfter);

        SubscribeLocalEvent<VampireComponent, VampireRejuvenateIActionEvent>(OnRejuvenateI);
        SubscribeLocalEvent<VampireComponent, VampireRejuvenateIIActionEvent>(OnRejuvenateII);

        SubscribeLocalEvent<VampireComponent, VampireClassSelectActionEvent>(OnClassSelect);

        Subs.BuiEvents<VampireComponent>(VampireClassUiKey.Key, subs =>
        {
            subs.Event<VampireClassChosenBuiMsg>(OnVampireClassChosen);
            subs.Event<VampireClassClosedBuiMsg>(OnVampireClassClosed);
        });
    }

    private void OnUseInHand(Entity<VampireDevourableComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled)
            return;

        var user = args.User;
        if (!TryComp<VampireComponent>(user, out var vamp))
            return;

        if (IsMouthBlocked(user))
        {
            _popup.PopupEntity(Loc.GetString("vampire-mouth-covered"), user, user);
            return;
        }

        if (vamp.MaxBloodFullness > 0f && vamp.BloodFullness >= vamp.MaxBloodFullness)
            return;

        if (!Exists(ent.Owner))
            return;

        var doAfterEv = new VampireDevourDoAfterEvent
        {
            BloodFullnessRestore = ent.Comp.BloodFullnessRestore
        };

        var dargs = new DoAfterArgs(EntityManager, user, ent.Comp.DevourDelay, doAfterEv, user, used: ent.Owner)
        {
            NeedHand = true,
            BreakOnHandChange = true,
            BreakOnDropItem = true,
            BreakOnMove = false,
            BreakOnDamage = false,
            AttemptFrequency = AttemptFrequency.StartAndEnd
        };

        if (_doAfter.TryStartDoAfter(dargs))
            args.Handled = true;
    }

    private void OnDevourDoAfter(EntityUid uid, VampireComponent comp, ref VampireDevourDoAfterEvent args)
    {
        if (args.Handled)
            return;

        if (args.Cancelled)
            return;

        if (args.Used is not { } used || !Exists(used))
            return;

        var wasStarving = comp.BloodFullness <= 0f;
        comp.BloodFullness = MathF.Min(comp.MaxBloodFullness, comp.BloodFullness + args.BloodFullnessRestore);
        var isStarving = comp.BloodFullness <= 0f;
        if (wasStarving != isStarving)
            _movementSpeed.RefreshMovementSpeedModifiers(uid);

        Dirty(uid, comp);
        UpdateVampireFedAlert(uid, comp);

        _audio.PlayPvs(_devourSound, uid);
        if (TryComp<StackComponent>(used, out var stack))
            _stack.TryUse((used, stack), 1);
        else
            QueueDel(used);

        args.Handled = true;
    }

    #region Helper Methods

    /// <summary>
    /// Check if tile coordinates are valid and not blocked
    /// </summary>
    internal bool IsValidTile(EntityCoordinates coords, EntityUid? gridUid = null, MapGridComponent? gridComp = null)
    {
        gridUid ??= _transform.GetGrid(coords);
        if (gridUid == null
            || (gridComp == null && !TryComp(gridUid.Value, out gridComp))
            || !_map.TryGetTileRef(gridUid.Value, gridComp, coords, out var tileRef))
            return false;

         return !_turf.IsSpace(tileRef) &&
             !_turf.IsTileBlocked(tileRef, CollisionGroup.Impassable) &&
             !IsTileBlockedByEntities(coords);
    }

    internal bool HasChosenClass(EntityUid uid)
        => TryComp<VampireComponent>(uid, out var vamp) && !string.IsNullOrWhiteSpace(vamp.ChosenClassId);

    internal bool ValidateVampireClass(EntityUid uid, VampireComponent comp, ProtoId<VampireClassPrototype>? requiredClass)
    {
        _ = uid;
        if (requiredClass == null)
            return true;

        return string.Equals(comp.ChosenClassId, requiredClass.Value.Id, StringComparison.Ordinal);
    }

    /// <summary>
    /// Common validation for vampire abilities
    /// component check + class validation + action cost
    /// </summary>
    internal bool ValidateVampireAbility(EntityUid uid, [NotNullWhen(true)] out VampireComponent? comp, ProtoId<VampireClassPrototype>? requiredClass = null, EntityUid? actionEntity = null)
    {
        if (!TryComp(uid, out comp))
            return false;

        if (!ValidateVampireClass(uid, comp, requiredClass))
            return false;

        if (actionEntity.HasValue && !CheckAndConsumeBloodCost(uid, comp, actionEntity.Value))
            return false;

        return true;
    }

    /// <summary>
    /// Unified blood cost checking and consumption
    /// </summary>
    internal bool CheckAndConsumeBloodCost(EntityUid uid, VampireComponent comp, EntityUid? actionEntity = null, int bloodCost = 0)
    {

        if (bloodCost <= 0 && actionEntity != null && TryComp<VampireActionComponent>(actionEntity.Value, out var vac))
        {
            if (comp.TotalBlood < vac.BloodToUnlock)
                return false;

            if (vac.BloodCost > 0)
                bloodCost = (int)vac.BloodCost;
        }
        else if (bloodCost <= 0)
        {
            _sawmill?.Error($"No action entity or no VampireActionComponent found for: {uid.ToString()}!");
            return false;
        }

        if (bloodCost <= 0)
            return true;

        if (comp.DrunkBlood < bloodCost)
        {
            _popup.PopupEntity(Loc.GetString("vampire-not-enough-blood"), uid, uid);
            return false;
        }

        comp.DrunkBlood -= bloodCost;
        Dirty(uid, comp);
        UpdateVampireAlert(uid);
        return true;
    }
    internal bool CheckAndConsumeActionCost(EntityUid uid, VampireComponent comp, EntityUid? actionEntity)
        => CheckAndConsumeBloodCost(uid, comp, actionEntity);

    internal bool IsProtectedByFaith(EntityUid target)
        => HasComp<BibleUserComponent>(target);

    private bool IsInvalidDrinkTarget(EntityUid user, EntityUid target, bool showPopup = true)
    {
        if (!HasComp<VampireComponent>(target) && !HasComp<VampireThrallComponent>(target))
            return false;

        if (showPopup)
            _popup.PopupEntity(Loc.GetString("vampire-drink-invalid-target"), user, user, PopupType.MediumCaution);

        return true;
    }

    /// <summary>
    /// Checks if a tile position is blocked by solid entities(walls etc.)
    /// </summary>
    internal bool IsTileBlockedByEntities(EntityCoordinates coords)
    {
        // Check for anchored entities in this position that block movement
        foreach (var ent in _lookup.GetEntitiesIntersecting(_transform.ToMapCoordinates(coords), LookupFlags.Static))
        {
            // Skip non anchored entities
            if (!Transform(ent).Anchored)
                continue;

            // Check if entity has a physics component with impassable collision
            if (TryComp<PhysicsComponent>(ent, out var physics) &&
                physics.CanCollide &&
                (physics.CollisionMask & (int) CollisionGroup.Impassable) != 0)
                return true;

            // Check for door components that typically block movement
            if (HasComp<Shared.Doors.Components.DoorComponent>(ent))
                return true;

            // Check entity prototype names for common wall/structure types
            if (TryComp(ent, out MetaDataComponent? meta) &&
                meta.EntityPrototype?.ID != null)
            {
                var id = meta.EntityPrototype.ID.ToLower();
                if (id.Contains("wall") || id.Contains("grille") || id.Contains("window") ||
                    id.Contains("reinforced") || id.Contains("solid"))
                    return true;
            }
        }
        return false;
    }

    #endregion

    #region Base Abilities
    private void OnToggleFangs(EntityUid uid, VampireComponent comp, ref VampireToggleFangsActionEvent args)
    {
        if (args.Handled)
            return;

        comp.FangsExtended = !comp.FangsExtended;
        if (!comp.FangsExtended)
            comp.IsDrinking = false;

        if (comp.ActionEntities.TryGetValue("ActionVampireToggleFangs", out var actionEntity) && _actions.GetAction(actionEntity) is { } action)
            _actions.SetToggled(action.AsNullable(), comp.FangsExtended);

        // Draws bloody fangs on the vampire's face
        _appearance.SetData(uid, VampireFangsVisuals.Extended, comp.FangsExtended);

        // Make the fangs state obvious to the player: a popup and a HUD alert while they are extended
        if (comp.FangsExtended)
        {
            _alerts.ShowAlert(uid, "VampireFangs");
            _popup.PopupEntity(Loc.GetString("vampire-fangs-extended"), uid, uid);
            _popup.PopupEntity(Loc.GetString("vampire-fangs-extended-others", ("vampire", Identity.Entity(uid, EntityManager))),
                uid, Filter.PvsExcept(uid), true);
        }
        else
        {
            _alerts.ClearAlert(uid, "VampireFangs");
            _popup.PopupEntity(Loc.GetString("vampire-fangs-retracted"), uid, uid);
        }

        Dirty(uid, comp);
        args.Handled = true;
    }

    private void OnAfterInteract(EntityUid uid, VampireComponent comp, ref AfterInteractEvent args)
    {
        if (args.Handled || !args.CanReach || !comp.FangsExtended || !Exists(args.Target))
            return;

        var target = args.Target.Value;

        if (target == uid
            || !HasComp<BloodstreamComponent>(target)
            || !HasComp<HumanoidAppearanceComponent>(target))
            return;

        if (IsInvalidDrinkTarget(uid, target))
            return;

        if (IsProtectedByFaith(target) && comp.FullPower != true)
        {
            _popup.PopupEntity(Loc.GetString("vampire-target-protected-by-faith"), uid, uid, Shared.Popups.PopupType.MediumCaution);
            return;
        }

        if (IsMouthBlocked(uid))
        {
            _popup.PopupEntity(Loc.GetString("vampire-mouth-covered"), uid, uid);
            return;
        }

        StartDrinkDoAfter(uid, comp, target, showPopup: true);
        args.Handled = true;
    }

    private void OnBeforeInteractHand(EntityUid uid, VampireComponent comp, ref BeforeInteractHandEvent args)
    {
        if (args.Handled || !comp.FangsExtended)
            return;

        var target = args.Target;
        if (!Exists(target)
            || target == uid
            || !HasComp<BloodstreamComponent>(target)
            || !HasComp<HumanoidAppearanceComponent>(target))
            return;

        if (IsInvalidDrinkTarget(uid, target))
            return;

        if (IsProtectedByFaith(target) && comp.FullPower != true)
        {
            _popup.PopupEntity(Loc.GetString("vampire-target-protected-by-faith"), uid, uid, Shared.Popups.PopupType.MediumCaution);
            return;
        }

        if (IsMouthBlocked(uid))
        {
            _popup.PopupEntity(Loc.GetString("vampire-mouth-covered"), uid, uid);
            return;
        }

        StartDrinkDoAfter(uid, comp, target, showPopup: true);
        args.Handled = true;
    }

    private void OnDrinkDoAfter(EntityUid uid, VampireComponent comp, ref VampireDrinkBloodDoAfterEvent args)
    {
        if (args.Handled)
            return;

        var wasStarving = comp.BloodFullness <= 0f;

        if (args.Cancelled)
        {
            comp.IsDrinking = false;
            return;
        }

        if (!comp.FangsExtended
            || args.Args.Target == null
            || !HasComp<BloodstreamComponent>(args.Args.Target.Value)
            || !HasComp<HumanoidAppearanceComponent>(args.Args.Target.Value))
        {
            comp.IsDrinking = false;
            return;
        }

        var target = args.Args.Target.Value;

        if (IsInvalidDrinkTarget(uid, target, showPopup: false))
        {
            comp.IsDrinking = false;
            return;
        }

        if (!comp.BloodDrunkFromTargets.TryGetValue(target, out var drunkFromTarget))
            drunkFromTarget = 0;

        if (drunkFromTarget >= comp.MaxBloodPerTarget)
        {
            _popup.PopupEntity(Loc.GetString("vampire-drink-target-maxed", ("amount", comp.MaxBloodPerTarget)), uid, uid, Shared.Popups.PopupType.MediumCaution);
            comp.IsDrinking = false;
            return;
        }

        var maxCanDrink = comp.MaxBloodPerTarget - drunkFromTarget;
        var actualSipAmount = MathF.Min(comp.SipAmount, maxCanDrink);

        if (_blood.TryModifyBloodLevel(target, -actualSipAmount * 2))
        {
            comp.DrunkBlood += (int)actualSipAmount;

            // Only blood of player-controlled victims counts towards progression, so it can't be farmed on monkeys
            if (IsProgressionTarget(target))
            {
                comp.TotalBlood += (int)actualSipAmount;
                comp.ProgressionVictims.Add(target);
                RaiseLocalEvent(uid, new VampireProgressionChangedEvent());
            }

            if (!comp.BloodDrunkFromTargets.ContainsKey(target))
                comp.BloodDrunkFromTargets[target] = 0;
            comp.BloodDrunkFromTargets[target] += (int)actualSipAmount;

            comp.BloodFullness = MathF.Min(comp.MaxBloodFullness, comp.BloodFullness + actualSipAmount);

            var isStarving = comp.BloodFullness <= 0f;
            if (wasStarving != isStarving)
                _movementSpeed.RefreshMovementSpeedModifiers(uid);

            // Base healing
            var baseHealSpec = new DamageSpecifier();
            baseHealSpec += new DamageSpecifier(_proto.Index<DamageGroupPrototype>(_bruteGroupId), -FixedPoint2.New(2));
            baseHealSpec += new DamageSpecifier(_proto.Index<DamageGroupPrototype>(_burnGroupId), -FixedPoint2.New(2));
            baseHealSpec += new DamageSpecifier(_proto.Index<DamageTypePrototype>(_poisonTypeId), -FixedPoint2.New(4));
            baseHealSpec += new DamageSpecifier(_proto.Index<DamageTypePrototype>(_oxyLossTypeId), -FixedPoint2.New(10));
            // Heal all body parts, otherwise Woundmed puts the heal into a single random part
            _damageableSystem.TryChangeDamage(uid, baseHealSpec, true, targetPart: TargetBodyPart.All);

            RaiseLocalEvent(uid, new VampireBloodDrankEvent(target, actualSipAmount));

            UpdateFullPower(uid, comp);

            _audio.PlayPvs(_biteSound, target, AudioParams.Default.WithVolume(-7f));
            var targetCoords = Transform(target).Coordinates;
            Spawn("WeaponArcBite", targetCoords);

            Dirty(uid, comp);

            UpdateVampireAlert(uid);
            UpdateVampireFedAlert(uid, comp);

            var currentDrunkFromTarget = comp.BloodDrunkFromTargets.GetValueOrDefault(target, 0);
            if (comp.FangsExtended && currentDrunkFromTarget < comp.MaxBloodPerTarget)
            {
                comp.IsDrinking = false;
                StartDrinkDoAfter(uid, comp, target, showPopup: false);
            }
            else
            {
                comp.IsDrinking = false;
                if (currentDrunkFromTarget >= comp.MaxBloodPerTarget)
                    _popup.PopupEntity(Loc.GetString("vampire-drink-target-hard-max", ("amount", comp.MaxBloodPerTarget)), uid, uid);
            }
        }
        else
            comp.IsDrinking = false;
    }

    partial void UpdateVampireAlert(EntityUid uid)
        => _alerts.ShowAlert(uid, "VampireBlood");

    partial void UpdateVampireFedAlert(EntityUid uid, VampireComponent? comp)
    {
        if (!Resolve(uid, ref comp, false))
            return;

        var frac = comp.MaxBloodFullness <= 0f ? 0f : comp.BloodFullness / comp.MaxBloodFullness;
        var sev = (short)Math.Clamp((int)MathF.Ceiling(frac * 4f) + 1, 1, 5);
        _alerts.ShowAlert(uid, "VampireFed", sev);
    }

    private void StartDrinkDoAfter(EntityUid uid, VampireComponent comp, EntityUid target, bool showPopup)
    {
        if (comp.IsDrinking)
            return;

        if (IsMouthBlocked(uid))
        {
            if (showPopup)
                _popup.PopupEntity(Loc.GetString("vampire-mouth-covered"), uid, uid);
            return;
        }

        var dargs = new DoAfterArgs(EntityManager, uid, TimeSpan.FromSeconds(1.25), new VampireDrinkBloodDoAfterEvent(), uid, target)
        {
            DistanceThreshold = 1.5f,
            BreakOnDamage = true,
            BreakOnHandChange = true,
            BreakOnMove = true,
            BreakOnWeightlessMove = true,
            AttemptFrequency = AttemptFrequency.StartAndEnd
        };

        if (_doAfter.TryStartDoAfter(dargs))
        {
            comp.IsDrinking = true;
            if (showPopup)
            {
                _popup.PopupEntity(Loc.GetString("vampire-drink-start", ("target", Identity.Entity(target, EntityManager))), uid, uid);

                // The bite is an attack, so the victim and everyone around should see it
                _popup.PopupEntity(Loc.GetString("vampire-drink-start-target", ("vampire", Identity.Entity(uid, EntityManager))),
                    target, target, Shared.Popups.PopupType.MediumCaution);
                _popup.PopupEntity(Loc.GetString("vampire-drink-start-others",
                        ("vampire", Identity.Entity(uid, EntityManager)),
                        ("target", Identity.Entity(target, EntityManager))),
                    uid,
                    Filter.PvsExcept(uid).RemoveWhereAttachedEntity(e => e == target),
                    true,
                    Shared.Popups.PopupType.MediumCaution);

                if (!IsProgressionTarget(target))
                    _popup.PopupEntity(Loc.GetString("vampire-drink-no-progression"), uid, uid, Shared.Popups.PopupType.SmallCaution);
            }
        }
    }

    private void OnGlare(EntityUid uid, VampireComponent comp, ref VampireGlareActionEvent args)
    {
        if (args.Handled
            || _mobState.IsIncapacitated(uid)
            || !comp.ActionEntities.TryGetValue("ActionVampireGlare", out var actionEntity))
            return;

        var seeEv = new CanSeeAttemptEvent();
        RaiseLocalEvent(uid, seeEv);
        if (seeEv.Blind || (TryComp<BlindableComponent>(uid, out var blind) && blind.IsBlind))
        {
            _popup.PopupEntity(Loc.GetString("vampire-glare-blind"), uid, uid, PopupType.MediumCaution);
            return;
        }

        if (!CheckAndConsumeBloodCost(uid, comp, actionEntity))
            return;

        var scale = TryComp<LimitedChargesComponent>(actionEntity, out var charges)
            ? charges.MaxCharges / 4f
            : 1f;

        var performerStunned = HasComp<StunnedComponent>(uid) || HasComp<KnockedDownComponent>(uid);

        _audio.PlayPvs(args.Sound, uid);

        // Find targets around the vampire
        var targets = _lookup.GetEntitiesInRange(uid, args.Range, LookupFlags.Dynamic | LookupFlags.Sundries);

        var ourXform = Transform(uid);
        var ourDirection = ourXform.LocalRotation.ToVec();
        var ourPosition = ourXform.LocalPosition;

        foreach (var target in targets)
        {
            if (target == uid || HasComp<VampireComponent>(target) || HasComp<VampireThrallComponent>(target))
                continue;

            if (!TryComp<StaminaComponent>(target, out var stam))
                continue;

            if (performerStunned)
            {
                _stun.TryAddParalyzeDuration(target, args.SideKnockdownDuration * scale);
                _stamina.TakeStaminaDamage(target, args.SideStaminaDamage * scale, stam, source: uid);
                continue;
            }

            var targetPosition = Transform(target).LocalPosition;
            var delta = targetPosition - ourPosition;
            var dot = delta.LengthSquared() < 0.01f
                ? 1f
                : Vector2.Dot(ourDirection, Vector2.Normalize(delta));

            var knockedDown = HasComp<KnockedDownComponent>(target);

            // If target in front
            if (dot > 0.7f && !knockedDown)
            {
                _stun.TryAddParalyzeDuration(target, args.FrontKnockdownDuration * scale);
                _stamina.TakeStaminaDamage(target, args.FrontStaminaDamage * scale, stam, source: uid);

                EnsureComp<MutedComponent>(target);
                Timer.Spawn(args.MuteDuration * scale, () =>
                {
                    if (Exists(target))
                        RemComp<MutedComponent>(target);
                });

                StartGlareDotEffect(target, uid, args.DotStaminaDamage * scale, 0, true);
                continue;
            }

            // If target behind
            if (dot < -0.7f && !knockedDown)
            {
                _stamina.TakeStaminaDamage(target, args.BehindStaminaDamage * scale, stam, source: uid);
            }
            else
            {
                _stun.TryAddParalyzeDuration(target, args.SideKnockdownDuration * scale);
                _stamina.TakeStaminaDamage(target, args.SideStaminaDamage * scale, stam, source: uid);
            }

            StartGlareDotEffect(target, uid, args.DotStaminaDamage * scale, 0, false);
        }

        args.Handled = true;
    }

    private void StartGlareDotEffect(EntityUid target, EntityUid source, float damage, int tickCount, bool doStaminaDamage)
    {
        const int MaxTicks = 10;

        if (tickCount >= MaxTicks || !Exists(target) || !Exists(source))
            return;

        if (doStaminaDamage && TryComp<StaminaComponent>(target, out var stam) && !stam.Critical)
            _stamina.TakeStaminaDamage(target, damage, stam, source: source);

        Timer.Spawn(TimeSpan.FromSeconds(1), () => StartGlareDotEffect(target, source, damage, tickCount + 1, doStaminaDamage));
    }

    private void OnRejuvenateI(EntityUid uid, VampireComponent comp, ref VampireRejuvenateIActionEvent args)
    {
        if (args.Handled
            || !comp.ActionEntities.TryGetValue("ActionVampireRejuvenateI", out var actionEntity)
            || !CheckAndConsumeBloodCost(uid, comp, actionEntity))
            return;

        if (TryComp<StaminaComponent>(uid, out var stamina))
        {
            _stamina.TakeStaminaDamage(uid, -stamina.StaminaDamage, stamina);
            _stamina.ExitStamCrit(uid, stamina);
            RemComp<ActiveStaminaComponent>(uid);
            _statusEffects.TryRemoveStatusEffect(uid, SharedStaminaSystem.StaminaLow);
            Dirty(uid, stamina);
        }

        _statusEffects.TryRemoveStatusEffect(uid, SharedStunSystem.StunId);
        _stun.TryUnstun(uid);
        RemComp<KnockedDownComponent>(uid);

        _audio.PlayPvs(args.Sound, uid);
        args.Handled = true;
    }

    private void OnRejuvenateII(EntityUid uid, VampireComponent comp, ref VampireRejuvenateIIActionEvent args)
    {
        if (args.Handled
            || !comp.ActionEntities.TryGetValue("ActionVampireRejuvenateII", out var actionEntity)
            || !CheckAndConsumeBloodCost(uid, comp, actionEntity))
            return;

        if (TryComp<StaminaComponent>(uid, out var stamina))
        {
            _stamina.TakeStaminaDamage(uid, -stamina.StaminaDamage, stamina);
            _stamina.ExitStamCrit(uid, stamina);
            RemComp<ActiveStaminaComponent>(uid);
            _statusEffects.TryRemoveStatusEffect(uid, SharedStaminaSystem.StaminaLow);
            Dirty(uid, stamina);
        }

        _statusEffects.TryRemoveStatusEffect(uid, SharedStunSystem.StunId);
        _stun.TryUnstun(uid);
        RemComp<KnockedDownComponent>(uid);

        PurgePoisonReagents(uid, 10f);
        ApplyBurstHeal(uid);

        _audio.PlayPvs(args.Sound, uid);
        args.Handled = true;
    }

    /// <summary>
    /// Clones a vampire appearance using Illusion settings and removes vital/mind components
    /// so the copy can serve as a non-breathing decoy or shadow remnant.
    /// </summary>
    public bool TrySpawnStrippedIllusionClone(EntityUid source, MapCoordinates coords, out EntityUid clone)
    {
        clone = EntityUid.Invalid;
        if (!_cloning.TryCloning(source, coords, _illusionCloningSettings, out var spawned))
            return false;

        foreach (var compType in _cloneComponentsToRemove)
        {
            RemComp(spawned.Value, compType);
        }

        clone = spawned.Value;
        return true;
    }

    /// <summary>
    /// Removes up to <paramref name="maxAmount"/> units of poison-metabolizing reagents from <paramref name="uid"/>'s bloodstream.
    /// </summary>
    public void PurgePoisonReagents(EntityUid uid, float maxAmount = 10f)
    {
        if (!TryComp<BloodstreamComponent>(uid, out var blood)
            || !_solution.ResolveSolution(uid, blood.BloodSolutionName, ref blood.BloodSolution, out var bloodstreamSolution))
            return;

        var maxRemove = FixedPoint2.New(maxAmount);
        var toRemove = FixedPoint2.Zero;
        var solEnt = blood.BloodSolution.Value;

        foreach (var quant in bloodstreamSolution.Contents.ToArray())
        {
            if (toRemove >= maxRemove)
                break;

            if (!_proto.TryIndex<ReagentPrototype>(quant.Reagent.Prototype, out var proto)
                || proto.Metabolisms == null
                || !proto.Metabolisms.Keys.Any(k => k.Id.Equals("Poison", StringComparison.OrdinalIgnoreCase)))
                continue;

            var removeAmt = FixedPoint2.Min(quant.Quantity, maxRemove - toRemove);
            _solution.RemoveReagent(solEnt, quant.Reagent, removeAmt);
            toRemove += removeAmt;
        }
    }

    /// <summary>
    /// Applies an instant burst heal across all body parts matching Rejuvenate II / Rally Thralls.
    /// </summary>
    public void ApplyBurstHeal(
        EntityUid uid,
        float brute = 10f,
        float burn = 10f,
        float poison = 10f,
        float asphyxiation = 50f)
    {
        var burstHeal = new DamageSpecifier();
        if (brute > 0f)
            burstHeal += new DamageSpecifier(_proto.Index<DamageGroupPrototype>(_bruteGroupId), -FixedPoint2.New(brute));
        if (burn > 0f)
            burstHeal += new DamageSpecifier(_proto.Index<DamageGroupPrototype>(_burnGroupId), -FixedPoint2.New(burn));
        if (poison > 0f)
            burstHeal += new DamageSpecifier(_proto.Index<DamageTypePrototype>(_poisonTypeId), -FixedPoint2.New(poison));
        if (asphyxiation > 0f)
            burstHeal += new DamageSpecifier(_proto.Index<DamageTypePrototype>(_oxyLossTypeId), -FixedPoint2.New(asphyxiation));

        if (burstHeal.DamageDict.Count > 0)
            _damageableSystem.TryChangeDamage(uid, burstHeal, true, targetPart: TargetBodyPart.All);
    }

    private void OnClassSelect(EntityUid uid, VampireComponent comp, ref VampireClassSelectActionEvent args)
    {
        if (args.Handled)
            return;

        if (HasChosenClass(uid))
        {
            args.Handled = true;
            return;
        }

        OpenClassUi(uid, comp);
        args.Handled = true;
        Dirty(uid, comp);
    }

    #endregion

    #region Full Power, Passives
    private void UpdateFullPower(EntityUid uid, VampireComponent comp)
    {
        int uniqueHumanoids = 0;
        foreach (var victim in comp.ProgressionVictims)
            if (Exists(victim) && HasComp<HumanoidAppearanceComponent>(victim))
                uniqueHumanoids++;
        comp.UniqueHumanoidVictims = uniqueHumanoids;
        var prev = comp.FullPower;
        comp.FullPower = comp.TotalBlood >= 1000 && uniqueHumanoids >= 8;
        if (!prev && comp.FullPower)
        {
            RemComp<WeakToHolyComponent>(uid);
            comp.Nullification = 0;
            comp.InHolyPlace = false;
            _popup.PopupEntity(Loc.GetString("vampire-full-power-achieved"), uid, uid, PopupType.Large);
            var ev = new VampireFullPowerAchievedEvent();
            RaiseLocalEvent(uid, ev);
        }
        Dirty(uid, comp);
    }

    private bool IsMouthBlocked(EntityUid uid)
    {
        if (!HasComp<InventoryComponent>(uid))
            return false;

        var slots = new[] { "mask", "head" };
        foreach (var slot in slots)
            if (_inventory.TryGetSlotEntity(uid, slot, out var ent) &&
                TryComp<IngestionBlockerComponent>(ent.Value, out var blocker) &&
                blocker.Enabled)

                return true;

        return false;
    }

    #endregion
}
