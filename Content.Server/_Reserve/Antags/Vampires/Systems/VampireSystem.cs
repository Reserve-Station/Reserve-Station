// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Actions;
using Content.Server.Antag;
using Content.Server._Reserve.Antags.Vampires.Components;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Body.Systems;
using Content.Server.Medical;
using Content.Goobstation.Common.Religion;
using Content.Goobstation.Shared.Bible;
using Content.Goobstation.Shared.Overlays;
using Content.Goobstation.Shared.Religion;
using Content.Goobstation.Shared.Religion.Nullrod.Components;
using Content.Server.Objectives.Components;
using Content.Server.Objectives.Systems;
using Content.Shared._Reserve.Antags.Vampires;
using Content.Shared._Reserve.Antags.Vampires.Components.Classes;
using Content.Shared._Reserve.Antags.Vampires.Prototypes;
using Content.Shared._Starlight.CollectiveMind;
using Content.Shared.Body.Components;
using Content.Shared.Chemistry.Components.SolutionManager;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Drunk;
using Content.Shared.Eye.Blinding.Components;
using Content.Shared._Reserve.Antags.Vampires.Components;
using Content.Shared.Alert;
using Content.Shared.Actions.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Maps;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Systems;
using Content.Server.Body.Components;
using Content.Shared.Nutrition.Components;
using Content.Shared.Objectives.Components;
using Content.Shared.Popups;
using Content.Shared.Stacks;
using Content.Shared.StatusEffectNew;
using Content.Shared.Stunnable;
using Content.Shared.Prayer;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Zombies;
using Robust.Shared.Audio;
using Robust.Shared.GameObjects;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics.Events;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Player;
using Robust.Shared.Timing;
using Prometheus;

namespace Content.Server._Reserve.Antags.Vampires.Systems;

public sealed partial class VampireSystem : EntitySystem
{
    # region Starlight data collection
    private static readonly Counter _vampireClasses = Metrics.CreateCounter(
        "Vampire_Classes",
        "Numbers of vampire classes chosen by players",
        ["class"]
    );
    #endregion
    [Dependency] private readonly ActionsSystem _actions = default!;
    [Dependency] private readonly AlertsSystem _alerts = default!;
    [Dependency] private readonly AntagSelectionSystem _antag = default!;
    [Dependency] private readonly BloodstreamSystem _blood = default!;
    [Dependency] private readonly BodySystem _body = default!;
    [Dependency] private readonly CollectiveMindUpdateSystem _collectiveMind = default!;
    [Dependency] private readonly SharedDrunkSystem _drunk = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfter = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly SharedStackSystem _stack = default!;
    [Dependency] private readonly SharedStunSystem _stun = default!;
    [Dependency] private readonly SharedStaminaSystem _stamina = default!;
    [Dependency] private readonly EntityLookupSystem _lookup = default!;
    [Dependency] private readonly SharedUserInterfaceSystem _ui = default!;
    [Dependency] private readonly IComponentFactory _componentFactory = default!;
    [Dependency] private readonly NumberObjectiveSystem _number = default!;
    [Dependency] private readonly IRobustRandom _rand = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly TurfSystem _turf = default!;
    [Dependency] private readonly SharedMapSystem _map = default!;
    [Dependency] private readonly StatusEffectsSystem _statusEffects = default!;
    [Dependency] private readonly ILogManager _log = default!;
    [Dependency] private readonly DamageableSystem _damageableSystem = default!;
    [Dependency] private readonly FlammableSystem _flammable = default!;
    [Dependency] private readonly MobThresholdSystem _mobThreshold = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly SharedNightVisionSystem _nightVision = default!;
    [Dependency] private readonly SharedAppearanceSystem _appearance = default!;
    [Dependency] private readonly Content.Shared.Mind.SharedMindSystem _mind = default!;
    [Dependency] private readonly MovementSpeedModifierSystem _movementSpeed = default!;
    [Dependency] private readonly VomitSystem _vomit = default!;
    private ISawmill? _sawmill;
    private static readonly ProtoId<DamageGroupPrototype> _bruteGroupId = "Brute";
    private static readonly ProtoId<DamageGroupPrototype> _burnGroupId = "Burn";
    private static readonly ProtoId<DamageGroupPrototype> _geneticGroupId = "Genetic";
    private static readonly ProtoId<DamageTypePrototype> _poisonTypeId = "Poison";
    private static readonly ProtoId<DamageTypePrototype> _oxyLossTypeId = "Asphyxiation";
    private static readonly ProtoId<DamageTypePrototype> _heatTypeId = "Heat";
    private static readonly ProtoId<ReagentPrototype> _allicinReagentId = "Allicin";
    private static readonly SoundSpecifier _spaceBurnSound = new SoundPathSpecifier("/Audio/Effects/lightburn.ogg");

    public override void Initialize()
    {
        base.Initialize();
        _sawmill = _log.GetSawmill("Vampire");

        SubscribeLocalEvent<VampireComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<VampireComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<VampireComponent, VampireProgressionChangedEvent>(OnProgressionChanged);
        SubscribeLocalEvent<VampireComponent, VampireBloodAlertEvent>(OnBloodAlertClick);
        SubscribeLocalEvent<VampireComponent, BibleSmiteUsed>(OnBibleSmite);
        SubscribeLocalEvent<VampireComponent, StartCollideEvent>(OnGarlicCollide);
        SubscribeLocalEvent<NullrodComponent, MeleeHitEvent>(OnNullrodMeleeHit);
        SubscribeLocalEvent<ActionsComponent, ComponentStartup>(OnActionsComponentStartup);
        SubscribeLocalEvent<VampireComponent, ComponentRemove>(OnComponentRemove);
        SubscribeLocalEvent<PlayerAttachedEvent>(OnPlayerAttached);
        InitializeAbilities();
        InitializeObjectives();
    }
    private void OnPlayerAttached(PlayerAttachedEvent ev)
    {
        if (!TryComp(ev.Entity, out VampireComponent? vampire))
            return;

        SyncVampireActions(ev.Entity, vampire);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (!_timing.IsFirstTimePredicted)
            return;

        var query = EntityQueryEnumerator<VampireComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (_timing.CurTime <= comp.NextUpdate)
                continue;

            comp.NextUpdate = _timing.CurTime + comp.UpdateDelay;

            // Dead vampires don't get hungry
            if (!_mobState.IsDead(uid))
            {
                ProcessBloodDecay(uid, comp);
                HandleGarlicInBody(uid, comp);
            }

            HandleHolyWater(uid, comp);
            HandleHolyPlace(uid, comp);
        }

        var sunlightQuery = EntityQueryEnumerator<VampireSunlightComponent, TransformComponent>();
        while (sunlightQuery.MoveNext(out var uid, out var sunlight, out var xform))
        {
            if (!TryComp<VampireComponent>(uid, out var vampire))
                continue;

            HandleSpaceExposure(uid, vampire, sunlight, xform);
        }
    }

    private void HandleSpaceExposure(EntityUid uid, VampireComponent vampire, VampireSunlightComponent sunlight, TransformComponent xform)
    {
        if (_container.IsEntityInContainer(uid))
        {
            ResetSpaceExposure(sunlight);
            return;
        }

        if (!IsInSpace(xform))
        {
            ResetSpaceExposure(sunlight);
            return;
        }

        if (TryComp<MobStateComponent>(uid, out var mobState) &&
            mobState.CurrentState == Shared.Mobs.MobState.Dead)
        {
            ResetSpaceExposure(sunlight);
            return;
        }

        var now = _timing.CurTime;

        var damageInterval = sunlight.DamageInterval;
        if (damageInterval < TimeSpan.FromSeconds(0.1f))
            damageInterval = TimeSpan.FromSeconds(0.1f);

        if (sunlight.TimeEnteredSpace == null)
        {
            sunlight.TimeEnteredSpace = now;
            sunlight.NextWarningPopup = now + sunlight.GracePeriod;
            sunlight.NextDamageTime = now + sunlight.GracePeriod + damageInterval;
        }

        var timeInSpace = now - sunlight.TimeEnteredSpace.Value;

        if (timeInSpace < sunlight.GracePeriod)
            return;

        if (_timing.CurTime >= sunlight.NextWarningPopup)
        {
            _popup.PopupEntity(Loc.GetString(sunlight.WarningPopup), uid, uid, PopupType.LargeCaution);
            sunlight.NextWarningPopup = _timing.CurTime + sunlight.WarningPopupCooldown;
        }

        var nextDamage = sunlight.NextDamageTime;
        if (nextDamage == null)
        {
            sunlight.NextDamageTime = now + damageInterval;
            nextDamage = sunlight.NextDamageTime;
        }
        if (_timing.CurTime < nextDamage)
            return;

        if (!ProcessSpaceExposureTick(uid, vampire, sunlight))
            return;

        sunlight.NextDamageTime = now + damageInterval;
    }

    private void ResetSpaceExposure(VampireSunlightComponent sunlight)
    {
        sunlight.TimeEnteredSpace = null;
        sunlight.NextDamageTime = null;
        sunlight.NextWarningPopup = TimeSpan.Zero;
    }

    private bool ProcessSpaceExposureTick(EntityUid uid, VampireComponent vampire, VampireSunlightComponent sunlight)
    {
        var hadBlood = vampire.DrunkBlood > 0;

        if (hadBlood)
        {
            DrainBlood(uid, vampire, sunlight);

        }
        else
        {
            if (!ApplyGeneticSpaceDamage(uid, sunlight))
                return false;
        }

        var damageable = CompOrNull<DamageableComponent>(uid);
        var thresholds = CompOrNull<MobThresholdsComponent>(uid);
        var healthy = IsAboveHalfHealth(uid, damageable, thresholds);

        var chance = hadBlood ? sunlight.BloodEffectChance : sunlight.BloodlessEffectChance;
        TryApplySpaceDamage(uid, healthy, chance, sunlight);

        return true;
    }

    private void DrainBlood(EntityUid uid, VampireComponent vampire, VampireSunlightComponent sunlight)
    {
        var drain = Math.Min(sunlight.BloodDrainPerInterval, vampire.DrunkBlood);
        if (drain <= 0)
            return;

        vampire.DrunkBlood -= drain;
        Dirty(uid, vampire);
    }

    private bool ApplyGeneticSpaceDamage(EntityUid uid, VampireSunlightComponent sunlight)
    {
        if (!_proto.TryIndex<DamageGroupPrototype>(_geneticGroupId, out var damageGroup))
            return true;

        var spec = new DamageSpecifier(damageGroup, sunlight.GeneticDamagePerInterval);
        _damageableSystem.TryChangeDamage(uid, spec, true);

        if (!TryComp(uid, out DamageableComponent? damageable) ||
            damageable == null ||
            !damageable.DamagePerGroup.TryGetValue(_geneticGroupId, out var geneticDamage))
        {
            return true;
        }

        _audio.PlayPvs(_spaceBurnSound, uid);

        if (geneticDamage < sunlight.GeneticDustThreshold)
            return true;

        DustEntity(uid);
        return false;
    }

    private void TryApplySpaceDamage(EntityUid uid, bool isHealthy, float chance, VampireSunlightComponent sunlight)
    {
        if (!_rand.Prob(Math.Clamp(chance, 0f, 1f)))
            return;

        if (isHealthy)
        {
            if (_proto.TryIndex(_heatTypeId, out var heat))
            {
                var spec = new DamageSpecifier(heat, sunlight.BurnDamage);
                _damageableSystem.TryChangeDamage(uid, spec, true);
            }
        }
        else
        {
            _flammable.AdjustFireStacks(uid, sunlight.FireStacksOnIgnite, ignite: true);
        }

        _audio.PlayPvs(_spaceBurnSound, uid);
    }

    private bool IsAboveHalfHealth(EntityUid uid, DamageableComponent? damageable, MobThresholdsComponent? thresholds)
    {
        damageable ??= CompOrNull<DamageableComponent>(uid);
        thresholds ??= CompOrNull<MobThresholdsComponent>(uid);

        if (damageable == null)
            return true;

        if (!_mobThreshold.TryGetDeadThreshold(uid, out var deadThreshold, thresholds) ||
            deadThreshold == null ||
            deadThreshold.Value == FixedPoint2.Zero)
        {
            return true;
        }

        var max = deadThreshold.Value.Float();
        if (max <= 0f)
            return true;

        var current = damageable.TotalDamage.Float();
        return current <= max * 0.5f;
    }

    private void DustEntity(EntityUid uid)
    {
        var coords = Transform(uid).Coordinates;
        QueueDel(uid);
        Spawn("Ash", coords);
        _popup.PopupEntity(Loc.GetString("admin-smite-turned-ash-other", ("name", uid)), uid, PopupType.LargeCaution);
    }

    private bool IsInSpace(TransformComponent xform)
    {
        if (xform.GridUid == null)
            return true;

        if (!TryComp(xform.GridUid.Value, out MapGridComponent? grid))
            return true;

        if (!_map.TryGetTileRef(xform.GridUid.Value, grid, xform.Coordinates, out var tileRef))
            return true;

        return _turf.IsSpace(tileRef);
    }

    /// <summary>
    /// Whether blood from this victim counts towards vampire progression.
    /// Only victims with a mind (players) count, mindless mobs like monkeys from cubes only feed the vampire.
    /// </summary>
    public bool IsProgressionTarget(EntityUid target)
        => _mind.TryGetMind(target, out _, out _);

    private bool ProcessBloodDecay(EntityUid uid, VampireComponent comp)
    {
        var before = comp.BloodFullness;
        var wasStarving = before <= 0f;
        var changed = false;

        if (before > 0f)
        {
            comp.BloodFullness = MathF.Max(0f, before - comp.FullnessDecayPerSecond);
            changed = !MathF.Abs(comp.BloodFullness - before).Equals(0f);

            if (changed)
            {
                Dirty(uid, comp);
                UpdateVampireFedAlert(uid, comp);
            }
        }

        var isStarving = comp.BloodFullness <= 0f;
        if (wasStarving != isStarving)
            _movementSpeed.RefreshMovementSpeedModifiers(uid);

        // When blood fullness is empty, burn stored blood
        if (comp.BloodFullness <= 0f && comp.StarvationDrunkBloodDrainPerSecond > 0 && comp.DrunkBlood > 0)
        {
            var drained = Math.Min(comp.DrunkBlood, comp.StarvationDrunkBloodDrainPerSecond);
            comp.DrunkBlood -= drained;
            Dirty(uid, comp);
            UpdateVampireAlert(uid);
            changed = true;
        }

        return changed;
    }

    private void RefreshAllActions(EntityUid uid, VampireComponent comp)
    {
        comp.LastRefreshedBloodLevel = comp.TotalBlood;
        foreach (var (_, actionEntity) in comp.ActionEntities)
            TryRefreshVampireAction(uid, actionEntity);
    }

    private void HandleClassSelection(EntityUid uid, VampireComponent comp)
    {
        if (HasChosenClass(uid))
            return;

        var classSelectAction = comp.ClassSelectActionId;

        if (comp.TotalBlood >= comp.ClassSelectThreshold && !comp.ActionEntities.ContainsKey(classSelectAction))
        {
            EntityUid? actionEntity = null;
            _actions.AddAction(uid, ref actionEntity, classSelectAction, uid);
            if (actionEntity != null)
            {
                comp.ActionEntities[classSelectAction] = actionEntity.Value;
                Dirty(uid, comp);
            }
        }

        if (comp.ActionEntities.TryGetValue(classSelectAction, out var classSelectActionEntity))
            TryRefreshVampireAction(uid, classSelectActionEntity);
    }

    private void OnProgressionChanged(EntityUid uid, VampireComponent comp, ref VampireProgressionChangedEvent args) =>
        SyncVampireActions(uid, comp);

    private void OnActionsComponentStartup(EntityUid uid, ActionsComponent _, ComponentStartup args)
    {
        if (!TryComp(uid, out VampireComponent? vampire))
            return;
        SyncVampireActions(uid, vampire);
    }

    private void SyncVampireActions(EntityUid uid, VampireComponent comp)
    {
        CleanMissingActions(comp);
        HandleClassSelection(uid, comp);
        EnsureNightVision(uid, comp);
        EnsureRejuvenateUpgrade(uid, comp);
        EnsureGargantuaUpgrades(uid, comp);
        TryGrantClassAbilities(uid, comp);
        RefreshAllActions(uid, comp);
    }

    private void EnsureNightVision(EntityUid uid, VampireComponent comp)
    {
        if (comp.NightVisionGranted || comp.TotalBlood < comp.NightVisionBloodThreshold)
            return;

        comp.NightVisionGranted = true;
        GrantNightVision(uid);
        _popup.PopupEntity(Loc.GetString("vampire-night-vision-gained"), uid, uid, PopupType.Large);
        Dirty(uid, comp);
    }

    private void GrantNightVision(EntityUid uid)
    {
        var nv = EnsureComp<NightVisionComponent>(uid);
        if (nv is { IsEquipment: false, ToggleActionEntity: null, ToggleAction: not null })
            _actions.AddAction(uid, ref nv.ToggleActionEntity, nv.ToggleAction);
        _nightVision.SetEnabled((uid, nv), true, uid);
        Dirty(uid, nv);
    }

    private void ReplaceActionPreservingCooldown(EntityUid uid, VampireComponent comp, EntProtoId newActionId, params EntProtoId[] oldActionIds)
    {
        TimeSpan? preservedStart = null;
        TimeSpan? preservedEnd = null;

        foreach (var oldId in oldActionIds)
        {
            if (!comp.ActionEntities.TryGetValue(oldId, out var oldAction))
                continue;

            if (_actions.GetAction(oldAction) is { } oldActionEnt && oldActionEnt.Comp.Cooldown is { } cd)
            {
                if (preservedEnd == null || cd.End > preservedEnd)
                {
                    preservedStart = cd.Start;
                    preservedEnd = cd.End;
                }
            }

            _actions.RemoveAction(uid, oldAction);
            comp.ActionEntities.Remove(oldId);
        }

        if (!comp.ActionEntities.ContainsKey(newActionId))
        {
            EntityUid? newAction = null;
            _actions.AddAction(uid, ref newAction, newActionId, uid);
            if (newAction != null)
            {
                comp.ActionEntities[newActionId] = newAction.Value;
                if (preservedStart != null && preservedEnd != null && preservedEnd > _timing.CurTime)
                    _actions.SetCooldown(newAction, preservedStart.Value, preservedEnd.Value);
            }
        }
    }

    private void EnsureGargantuaUpgrades(EntityUid uid, VampireComponent comp)
    {
        if (!HasComp<GargantuaComponent>(uid))
            return;

        const string gargRejuvId = "ActionVampireGargantuaRejuvenate";
        if (!comp.ActionEntities.ContainsKey(gargRejuvId))
        {
            ReplaceActionPreservingCooldown(uid, comp, gargRejuvId, comp.RejuvenateActions.ToArray());
            Dirty(uid, comp);
        }

        const string swellI = "ActionVampireBloodSwell";
        const string swellII = "ActionVampireBloodSwellII";
        var tier2Threshold = GetActionBloodThreshold(swellII);
        if (comp.TotalBlood >= tier2Threshold)
        {
            if (!comp.ActionEntities.ContainsKey(swellII) || comp.ActionEntities.ContainsKey(swellI))
            {
                ReplaceActionPreservingCooldown(uid, comp, swellII, swellI);
                Dirty(uid, comp);
            }
        }
    }

    private void CleanMissingActions(VampireComponent comp)
    {
        if (comp.ActionEntities.Count == 0)
            return;

        var snapshot = new List<KeyValuePair<EntProtoId, EntityUid>>(comp.ActionEntities);
        foreach (var pair in snapshot)
        {
            if (Exists(pair.Value))
                continue;

            comp.ActionEntities.Remove(pair.Key);
        }
    }

    private void OnStartup(EntityUid uid, VampireComponent comp, ComponentStartup args)
    {
        _ui.SetUi(uid, VampireClassUiKey.Key, new InterfaceData("VampireClassBui", interactionRange: 0f));
        _ui.SetUi(uid, VampireLocateUiKey.Key, new InterfaceData("VampireLocateBui", interactionRange: 0f));

        EnsureComp<VampireSunlightComponent>(uid);
        EnsureComp<ZombieImmuneComponent>(uid);
        var weak = EnsureComp<WeakToHolyComponent>(uid);
        weak.AlwaysTakeHoly = true;
        Dirty(uid, weak);

        foreach (var actionId in comp.BaseVampireActions)
        {
            EntityUid? action = null;

            _actions.AddAction(uid, ref action, actionId, uid);

            if (action != null)
                comp.ActionEntities[actionId] = action.Value;
        }
        RemComp<HungerComponent>(uid);
        RemComp<ThirstComponent>(uid);
        RemComp<RespiratorComponent>(uid);

        _alerts.ClearAlertCategory(uid, "Hunger");

        UpdateVampireAlert(uid);
        UpdateVampireFedAlert(uid, comp);

        SyncVampireActions(uid, comp);
        _movementSpeed.RefreshMovementSpeedModifiers(uid);

    }

    private void OnShutdown(EntityUid uid, VampireComponent comp, ComponentShutdown args)
    {
        RemComp<NightVisionComponent>(uid);
        RemComp<WeakToHolyComponent>(uid);
        if (comp.FangsExtended)
        {
            comp.FangsExtended = false;
            _appearance.SetData(uid, VampireFangsVisuals.Extended, false);
            _alerts.ClearAlert(uid, "VampireFangs");
        }
        if (TryComp<VampireDrainBeamComponent>(uid, out var drainBeamComp))
        {
            foreach (var connection in drainBeamComp.ActiveBeams.Values)
            {
                var removeEvent = new VampireDrainBeamEvent(GetNetEntity(connection.Source), GetNetEntity(connection.Target), false);
                RaiseNetworkEvent(removeEvent);
            }
            drainBeamComp.ActiveBeams.Clear();
        }

        if (TryComp<UmbraeComponent>(uid, out var umbrae))
        {
            umbrae.ShadowBoxingActive = false;
            umbrae.ShadowBoxingTarget = null;
            umbrae.ShadowBoxingEndTime = null;
            umbrae.ShadowBoxingLoopRunning = false;
        }
    }

    partial void UpdateVampireAlert(EntityUid uid);
    partial void UpdateVampireFedAlert(EntityUid uid, VampireComponent? comp);

    private void TryRefreshVampireAction(EntityUid owner, EntityUid? actionEntity)
    {
        if (actionEntity == null
            || _actions.GetAction(actionEntity) is not { } action
            || !TryComp<VampireComponent>(owner, out var vamp))
            return;

        if (!TryComp<VampireActionComponent>(actionEntity.Value, out var vac))
        {
            _actions.SetEnabled(action.AsNullable(), true);
            return;
        }

        var enabled = vamp.TotalBlood >= vac.BloodToUnlock &&
             (vac.RequiredClass == null || ValidateVampireClass(owner, vamp, vac.RequiredClass));

        _actions.SetEnabled(action.AsNullable(), enabled);
    }

    private void TryGrantClassAbilities(EntityUid uid, VampireComponent comp)
    {
        if (string.IsNullOrWhiteSpace(comp.ChosenClassId))
            return;

        if (!_proto.TryIndex<VampireClassPrototype>(comp.ChosenClassId, out var classProto))
            return;

        foreach (var actionId in classProto.Actions)
            GrantAbility(uid, comp, actionId);
    }

    private void GrantAbility(EntityUid uid, VampireComponent comp, EntProtoId actionId)
    {
        if (comp.ActionEntities.ContainsKey(actionId))
            return;

        EntityUid? field = null;
        GrantAbility(uid, comp, ref field, actionId);
    }

    private void GrantAbility(EntityUid uid, VampireComponent comp, ref EntityUid? field, EntProtoId actionId)
    {
        if (field != null)
            return;

        var threshold = GetActionBloodThreshold(actionId);

        if (comp.TotalBlood >= threshold)
        {
            _actions.AddAction(uid, ref field, actionId, uid);
            if (field != null)
            {
                comp.ActionEntities[actionId] = field.Value;
                Dirty(uid, comp);
            }
        }
    }

    private void OnComponentRemove(EntityUid uid, VampireComponent comp, ComponentRemove _)
        => TryRemoveAbilities(uid, comp);

    private void TryRemoveAbilities(EntityUid uid, VampireComponent comp)
    {
        foreach (var (_, action) in comp.ActionEntities)
            _actions.RemoveAction(uid, action);
        comp.ActionEntities.Clear();
        Dirty(uid, comp);
    }


    private int GetActionBloodThreshold(EntProtoId actionId)
    {
        if (_proto.TryIndex<EntityPrototype>(actionId, out var proto) &&
            proto.TryGetComponent<VampireActionComponent>(out var vac, _componentFactory))
            return vac.BloodToUnlock;
        return 0;
    }
    private void EnsureRejuvenateUpgrade(EntityUid uid, VampireComponent comp)
    {
        if (HasComp<GargantuaComponent>(uid))
            return;

        if (comp.RejuvenateActions.Count < 2)
        {
            _sawmill?.Error($"Vampire {ToPrettyString(uid)} missing rejuvenate action config");
            return;
        }

        var rejuvenateI = comp.RejuvenateActions[0];
        var rejuvenateII = comp.RejuvenateActions[1];

        var unlockThreshold = GetActionBloodThreshold(rejuvenateII);
        if (comp.TotalBlood < unlockThreshold)
            return;

        if (!comp.ActionEntities.ContainsKey(rejuvenateII) || comp.ActionEntities.ContainsKey(rejuvenateI))
            ReplaceActionPreservingCooldown(uid, comp, rejuvenateII, rejuvenateI);

        if (comp.ActionEntities.TryGetValue(rejuvenateII, out var secondAction))
            TryRefreshVampireAction(uid, secondAction);

        Dirty(uid, comp);
    }

    public void AdjustNullification(EntityUid uid, VampireComponent comp, int delta)
    {
        if (comp.FullPower && delta > 0)
            return;

        var next = Math.Clamp(comp.Nullification + delta, 0, comp.MaxNullification);
        if (next == comp.Nullification)
            return;

        var wasBlocked = comp.Nullification >= comp.NullificationBlockThreshold;
        comp.Nullification = next;
        Dirty(uid, comp);

        if (!wasBlocked && next >= comp.NullificationBlockThreshold)
            _popup.PopupEntity(Loc.GetString("vampire-nullification-maxed"), uid, uid, PopupType.LargeCaution);
    }

    private void OnNullrodMeleeHit(Entity<NullrodComponent> ent, ref MeleeHitEvent args)
    {
        if (!args.IsHit || !HasComp<BibleUserComponent>(args.User))
            return;

        foreach (var hit in args.HitEntities)
        {
            if (!TryComp<VampireComponent>(hit, out var vamp) || vamp.FullPower)
                continue;

            AdjustNullification(hit, vamp, vamp.NullRodNullification);
            _popup.PopupEntity(Loc.GetString("vampire-nullified-hit", ("amount", vamp.Nullification)), hit, hit, PopupType.MediumCaution);
        }
    }

    private void OnBibleSmite(Entity<VampireComponent> ent, ref BibleSmiteUsed args)
    {
        if (ent.Comp.FullPower)
            return;

        AdjustNullification(ent.Owner, ent.Comp, ent.Comp.NullRodNullification);
    }

    private void OnBloodAlertClick(Entity<VampireComponent> ent, ref VampireBloodAlertEvent args)
    {
        var comp = ent.Comp;
        var msg = comp.Nullification > 0 && !comp.FullPower
            ? Loc.GetString("vampire-blood-alert-popup-nullified",
                ("usable", comp.DrunkBlood),
                ("total", comp.TotalBlood),
                ("victims", comp.UniqueHumanoidVictims),
                ("nullification", comp.Nullification))
            : Loc.GetString("vampire-blood-alert-popup",
                ("usable", comp.DrunkBlood),
                ("total", comp.TotalBlood),
                ("victims", comp.UniqueHumanoidVictims));

        _popup.PopupEntity(msg, ent.Owner, ent.Owner, PopupType.Large);
    }

    private FixedPoint2 GetTotalReagentAcrossBody(EntityUid uid, ProtoId<ReagentPrototype> reagentId)
    {
        var total = _solution.GetTotalPrototypeQuantity(uid, reagentId);
        foreach (var stomach in _body.GetBodyOrganEntityComps<StomachComponent>(uid))
        {
            if (_solution.ResolveSolution(stomach.Owner, Content.Shared.Body.Systems.StomachSystem.DefaultSolutionName, ref stomach.Comp1.Solution, out var sol))
                total += sol.GetTotalPrototypeQuantity(reagentId);
        }

        return total;
    }

    private void HandleGarlicInBody(EntityUid uid, VampireComponent comp)
    {
        if (_timing.CurTime < comp.NextGarlicTime)
            return;

        if (GetTotalReagentAcrossBody(uid, _allicinReagentId) >= FixedPoint2.New(1))
            TriggerGarlicReaction(uid, comp);
    }

    private void OnGarlicCollide(Entity<VampireComponent> ent, ref StartCollideEvent args)
    {
        if (_timing.CurTime < ent.Comp.NextGarlicTime)
            return;

        var other = args.OtherEntity;
        if (HasComp<MobStateComponent>(other))
            return;

        var hasGarlic = _solution.GetTotalPrototypeQuantity(other, _allicinReagentId) > FixedPoint2.Zero
            || (TryComp<FlavorProfileComponent>(other, out var flavor) && flavor.Flavors.Contains("garlic"));

        if (!hasGarlic)
            return;

        TriggerGarlicReaction(ent.Owner, ent.Comp);
    }

    private void TriggerGarlicReaction(EntityUid uid, VampireComponent comp)
    {
        comp.NextGarlicTime = _timing.CurTime + comp.GarlicCooldown;
        _popup.PopupEntity(Loc.GetString("vampire-garlic-vomit"), uid, uid, PopupType.MediumCaution);
        _vomit.Vomit(uid);
        _drunk.TryApplyDrunkenness(uid, TimeSpan.FromSeconds(60));
    }

    private void HandleHolyWater(EntityUid uid, VampireComponent comp)
    {
        if (comp.FullPower || comp.UniqueHumanoidVictims < 1)
            return;

        if (_timing.CurTime < comp.NextHolyWaterTick)
            return;

        var holywater = GetTotalReagentAcrossBody(uid, comp.HolyWaterReagentId);
        if (holywater <= FixedPoint2.Zero)
            return;

        if (TryComp(uid, out MobStateComponent? mobState) && mobState.CurrentState == Shared.Mobs.MobState.Dead)
            return;

        comp.NextHolyWaterTick = _timing.CurTime + comp.HolyTickDelay;

        AdjustNullification(uid, comp, comp.HolyWaterNullification);
        if (_rand.Prob(0.2f))
            _vomit.Vomit(uid);

        if (comp.DrunkBlood > 0)
        {
            comp.DrunkBlood = Math.Max(0, comp.DrunkBlood - 3);
            Dirty(uid, comp);

            ApplyGroupDamage(uid, _bruteGroupId, 3f);

            if (TryComp(uid, out StaminaComponent? stamina))
                _stamina.TakeStaminaDamage(uid, 10f, stamina);

            return;
        }

        ApplyGroupDamage(uid, _burnGroupId, 2f);
        if (_rand.Prob(0.25f))
            _flammable.AdjustFireStacks(uid, 2f, ignite: true);
    }

    private void HandleHolyPlace(EntityUid uid, VampireComponent comp)
    {
        if (_timing.CurTime < comp.NextHolyPlaceTick)
            return;

        var inHoly = !comp.FullPower
            && comp.UniqueHumanoidVictims >= 1
            && !(TryComp(uid, out MobStateComponent? mobState) && mobState.CurrentState == Shared.Mobs.MobState.Dead)
            && IsInHolyPlace(uid, comp);

        if (comp.InHolyPlace != inHoly)
        {
            comp.InHolyPlace = inHoly;
            Dirty(uid, comp);
        }

        if (!inHoly)
            return;

        comp.NextHolyPlaceTick = _timing.CurTime + comp.HolyTickDelay;

        if (_timing.CurTime >= comp.NextHolyPlacePopup)
        {
            _popup.PopupEntity(Loc.GetString("vampire-holy-place-burn"), uid, uid, PopupType.MediumCaution);
            comp.NextHolyPlacePopup = _timing.CurTime + TimeSpan.FromSeconds(5);
        }

        var health = GetApproximateHealth(uid);
        if (health <= 50f)
        {
            _flammable.AdjustFireStacks(uid, 3f, ignite: true);
            return;
        }

        if (_proto.TryIndex<DamageTypePrototype>(_heatTypeId, out var heat))
        {
            var spec = new DamageSpecifier(heat, FixedPoint2.New(3f));
            _damageableSystem.TryChangeDamage(uid, spec, true);
        }
    }

    private bool IsInHolyPlace(EntityUid uid, VampireComponent comp)
    {
        if (_container.IsEntityInContainer(uid))
            return false;

        var coords = Transform(uid).Coordinates;
        foreach (var ent in _lookup.GetEntitiesInRange(coords, comp.HolyPlaceRange, LookupFlags.Static | LookupFlags.Dynamic | LookupFlags.Sundries))
        {
            if (ent == uid)
                continue;

            if (!HasComp<PrayableComponent>(ent))
                continue;

            if (!Transform(ent).Anchored)
                continue;

            return true;
        }

        return false;
    }

    private float GetApproximateHealth(EntityUid uid)
    {
        if (!TryComp(uid, out DamageableComponent? damageable))
            return 100f;

        if (!_mobThreshold.TryGetDeadThreshold(uid, out var deadThreshold, CompOrNull<MobThresholdsComponent>(uid))
            || deadThreshold == null
            || deadThreshold.Value == FixedPoint2.Zero)
        {
            return 100f - damageable.TotalDamage.Float();
        }

        return deadThreshold.Value.Float() - damageable.TotalDamage.Float();
    }

    private void ApplyGroupDamage(EntityUid uid, ProtoId<DamageGroupPrototype> groupId, float amount)
    {
        if (!_proto.TryIndex<DamageGroupPrototype>(groupId, out var group))
            return;

        var spec = new DamageSpecifier(group, FixedPoint2.New(amount));
        _damageableSystem.TryChangeDamage(uid, spec, true);
    }

    private void OpenClassUi(EntityUid uid, VampireComponent comp)
    {
        if (!string.IsNullOrWhiteSpace(comp.ChosenClassId))
            return;
        _ui.CloseUi(uid, VampireClassUiKey.Key);
        _ui.OpenUi(uid, VampireClassUiKey.Key, uid);
    }

    private void OnVampireClassChosen(EntityUid uid, VampireComponent comp, VampireClassChosenBuiMsg msg)
    {
        if (!string.IsNullOrWhiteSpace(comp.ChosenClassId))
        {
            _ui.CloseUi(uid, VampireClassUiKey.Key);
            return;
        }

        if (string.IsNullOrWhiteSpace(msg.Choice) || !_proto.TryIndex<VampireClassPrototype>(msg.Choice, out var classProto))
        {
            _ui.CloseUi(uid, VampireClassUiKey.Key);
            return;
        }

        var reg = _componentFactory.GetRegistration(classProto.ClassComponent, ignoreCase: true);
        var classComp = _componentFactory.GetComponent(reg.Type);
        EntityManager.AddComponent(uid, classComp);

        if (classProto.ID == "Umbrae")
        {
            comp.NightVisionGranted = true;
            GrantNightVision(uid);
        }
        else if (classProto.ID == "Dantalion")
        {
            var cm = EnsureComp<CollectiveMindComponent>(uid);
            cm.Channels.Add("Dantalion");
            cm.DefaultChannel ??= "Dantalion";
            _collectiveMind.UpdateCollectiveMind(uid, cm);
            Dirty(uid, cm);
        }

        comp.ChosenClassId = classProto.ID;
        _vampireClasses.WithLabels(classProto.ID).Inc();

        if (classProto.BriefingText != null)
            _antag.SendBriefing(uid, Loc.GetString(classProto.BriefingText), classProto.BriefingColor, classProto.BriefingSound);

        var classSelectAction = comp.ClassSelectActionId;
        if (comp.ActionEntities.TryGetValue(classSelectAction, out var actionEntity))
        {
            _actions.RemoveAction(uid, actionEntity);
            comp.ActionEntities.Remove(classSelectAction);
        }

        _ui.CloseUi(uid, VampireClassUiKey.Key);

        SyncVampireActions(uid, comp);

        Dirty(uid, comp);
    }

    private void OnVampireClassClosed(EntityUid uid, VampireComponent comp, VampireClassClosedBuiMsg _)
    {
        if (!string.IsNullOrWhiteSpace(comp.ChosenClassId))
            return;

        _sawmill?.Debug($"Vampire class UI closed without selection for {ToPrettyString(uid)} (blood={comp.TotalBlood})");
    }

    #region Objectives
    private void InitializeObjectives()
    {
        SubscribeLocalEvent<BloodDrainConditionComponent, ObjectiveGetProgressEvent>(OnBloodDrainGetProgress);
        SubscribeLocalEvent<VampireSuckConditionComponent, ObjectiveGetProgressEvent>(OnBloodSuckGetProgress);
    }

    private void OnBloodDrainGetProgress(EntityUid uid, BloodDrainConditionComponent comp, ref ObjectiveGetProgressEvent args)
    {
        var target = _number.GetTarget(uid);
        if (args.Mind.OwnedEntity != null && TryComp<VampireComponent>(args.Mind.OwnedEntity.Value, out var vampComp))
            args.Progress = target > 0 ? MathF.Min(vampComp.TotalBlood / target, 1f) : 1f;
        else
            args.Progress = 0f;
    }

    private void OnBloodSuckGetProgress(EntityUid uid, VampireSuckConditionComponent comp, ref ObjectiveGetProgressEvent args)
    {
        var target = _number.GetTarget(uid);
        if (args.Mind.OwnedEntity != null && TryComp<VampireComponent>(args.Mind.OwnedEntity.Value, out var vampComp))
            args.Progress = target > 0 ? MathF.Min((float) vampComp.ProgressionVictims.Count / target, 1f) : 1f;
        else
            args.Progress = 0f;
    }

    #endregion
}
