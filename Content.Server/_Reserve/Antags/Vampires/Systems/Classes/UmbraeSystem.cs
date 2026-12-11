// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Numerics;
using Content.Goobstation.Common.Weapons.Ranged;
using Content.Goobstation.Shared.LightDetection.Components;
using Content.Server.Actions;
using Content.Goobstation.Common.Religion;
using Content.Server.Light.Components;
using Content.Server.Light.EntitySystems;
using Content.Server.Temperature.Components;
using Content.Server.Temperature.Systems;
using Content.Shared._Reserve.Antags.Vampires;
using Content.Shared._Reserve.Antags.Vampires.Components;
using Content.Shared._Reserve.Antags.Vampires.Components.Classes;
using Content.Shared._Reserve.Examine;
using Content.Shared.Alert;
using Content.Shared.Atmos.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Events;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Humanoid;
using Content.Shared.Interaction;
using Content.Shared.Inventory;
using Content.Shared.Light.Components;
using Content.Shared.Light.EntitySystems;
using Content.Shared.Mobs.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.Physics;
using Content.Shared.Popups;
using Content.Shared.Projectiles;
using Content.Shared.Stealth;
using Content.Shared.Stealth.Components;
using Content.Shared.Temperature.Components;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Spawners;
using Robust.Shared.Timing;
using Content.Shared.Mobs;

namespace Content.Server._Reserve.Antags.Vampires.Systems;

public sealed class UmbraeSystem : EntitySystem
{
    private static readonly ProtoId<DamageTypePrototype> _bluntTypeId = "Blunt";

    [Dependency] private readonly VampireSystem _vampire = default!;

    [Dependency] private readonly ActionsSystem _actions = default!;
    [Dependency] private readonly AlertsSystem _alerts = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfter = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly EntityLookupSystem _lookup = default!;
    [Dependency] private readonly SharedInteractionSystem _interaction = default!;
    [Dependency] private readonly SharedStealthSystem _stealth = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly IRobustRandom _rand = default!;
    [Dependency] private readonly InventorySystem _inventory = default!;
    [Dependency] private readonly HandheldLightSystem _handheldLight = default!;
    [Dependency] private readonly UnpoweredFlashlightSystem _unpoweredLight = default!;
    [Dependency] private readonly MovementSpeedModifierSystem _movement = default!;

    [Dependency] private readonly PoweredLightSystem _poweredLightSystem = default!;
    [Dependency] private readonly TemperatureSystem _temperatureSystem = default!;
    [Dependency] private readonly DamageableSystem _damageableSystem = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly SharedEyeSystem _eye = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<VampireComponent, VampireCloakOfDarknessActionEvent>(OnCloakOfDarkness);
        SubscribeLocalEvent<VampireComponent, VampireUmbralSightActionEvent>(OnUmbralSight);
        SubscribeLocalEvent<VampireComponent, VampireDarkPassageActionEvent>(OnDarkPassage);
        SubscribeLocalEvent<VampireComponent, VampireExtinguishActionEvent>(OnExtinguish);
        SubscribeLocalEvent<VampireComponent, VampireEternalDarknessActionEvent>(OnEternalDarkness);
        SubscribeLocalEvent<VampireComponent, VampireShadowAnchorActionEvent>(OnShadowAnchor);
        SubscribeLocalEvent<VampireComponent, VampireShadowAnchorDoAfterEvent>(OnShadowAnchorDoAfter);
        SubscribeLocalEvent<VampireComponent, VampireShadowBoxingActionEvent>(OnShadowBoxing);
        SubscribeLocalEvent<VampireComponent, VampireShadowSnareActionEvent>(OnShadowSnare);

        SubscribeLocalEvent<UmbraeComponent, VampireBloodDrankEvent>(OnBloodDrank);
        SubscribeLocalEvent<UmbraeComponent, ComponentShutdown>(OnUmbraeShutdown);
        SubscribeLocalEvent<UmbraeComponent, VampireFullPowerAchievedEvent>(OnFullPower);
        SubscribeLocalEvent<UmbraeComponent, MobStateChangedEvent>(OnUmbraeMobStateChanged);
        SubscribeLocalEvent<UmbraeComponent, RefreshMovementSpeedModifiersEvent>(OnCloakRefreshMovementSpeed);
        SubscribeLocalEvent<UmbraeComponent, BeforeDamageChangedEvent>(OnUmbraeDamageChanged);
        SubscribeLocalEvent<MobStateComponent, AmmoShotUserEvent>(OnAmmoShot);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<UmbraeComponent, TransformComponent, StealthComponent>();
        while (query.MoveNext(out var uid, out var umbrae, out var xform, out var stealth))
        {
            if (!umbrae.CloakOfDarknessActive)
                continue;

            if (HasComp<OnFireComponent>(uid))
            {
                DeactivateCloakOfDarkness(uid, umbrae);
                SetCloakActionToggled(uid, false);
                _popup.PopupEntity(Loc.GetString("action-vampire-cloak-of-darkness-fire"), uid, uid, PopupType.SmallCaution);
                continue;
            }

            var visibility = GetCloakOfDarknessVisibility(uid, xform, umbrae);
            _stealth.SetVisibility(uid, visibility, stealth);
        }
    }

    private void OnUmbraeShutdown(Entity<UmbraeComponent> ent, ref ComponentShutdown args)
    {
        var uid = ent.Owner;
        var umbrae = ent.Comp;

        foreach (var snare in umbrae.PlacedSnares)
        {
            if (Exists(snare))
                QueueDel(snare);
        }
        umbrae.PlacedSnares.Clear();

        if (umbrae.SpawnedShadowAnchorBeacon is { } beacon && Exists(beacon))
            QueueDel(beacon);
        umbrae.SpawnedShadowAnchorBeacon = null;

        if (umbrae.EternalDarknessAuraEntity is { } aura && Exists(aura))
            QueueDel(aura);
        umbrae.EternalDarknessAuraEntity = null;
        umbrae.EternalDarknessActive = false;
        umbrae.EternalDarknessLoopId++;

        if (umbrae.UmbralSightActive)
        {
            umbrae.UmbralSightActive = false;
            _eye.SetDrawFov(uid, true);
            RemComp<ExamineThroughWallsComponent>(uid);
        }

        if (umbrae.CloakOfDarknessActive)
            DeactivateCloakOfDarkness(uid, umbrae);

        umbrae.ShadowBoxingActive = false;
        umbrae.ShadowBoxingTarget = null;
        umbrae.ShadowBoxingEndTime = null;
        umbrae.ShadowBoxingLoopRunning = false;
    }

    private void OnBloodDrank(EntityUid uid, UmbraeComponent umbrae, ref VampireBloodDrankEvent args)
    {
        if (!TryComp<VampireComponent>(uid, out var vampire))
            return;

        if (vampire.TotalBlood < 300)
            return;

        TryBreakRandomLightNear(uid, 8f);
    }

    private void OnUmbraeMobStateChanged(EntityUid uid, UmbraeComponent umbrae, ref MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Alive)
            return;

        if (umbrae.CloakOfDarknessActive)
        {
            DeactivateCloakOfDarkness(uid, umbrae);
            SetCloakActionToggled(uid, false);
        }

        if (args.NewMobState == MobState.Dead
            && umbrae.EternalDarknessActive
            && TryComp<VampireComponent>(uid, out var vampire))
        {
            DeactivateEternalDarkness(uid, vampire, umbrae);
        }
    }

    private void SetCloakActionToggled(EntityUid uid, bool toggled)
    {
        if (TryComp<VampireComponent>(uid, out var vampire)
            && vampire.ActionEntities.TryGetValue("ActionVampireCloakOfDarkness", out var actionEntity)
            && _actions.GetAction(actionEntity) is { } action)
        {
            _actions.SetToggled(action.AsNullable(), toggled);
        }
    }

    private void TryBreakRandomLightNear(EntityUid uid, float range)
    {
        var center = Transform(uid).Coordinates;
        var list = new List<EntityUid>();

        foreach (var ent in _lookup.GetEntitiesInRange(center, range))
        {
            if (TryComp<PoweredLightComponent>(ent, out var light) && light.On)
                list.Add(ent);
        }

        if (list.Count == 0)
            return;

        var pick = _rand.Pick(list);

        if (TryComp<PoweredLightComponent>(pick, out var pl))
            _poweredLightSystem.TryDestroyBulb(pick, pl);
    }

    private void OnCloakOfDarkness(EntityUid uid, VampireComponent comp, ref VampireCloakOfDarknessActionEvent args)
    {
        if (args.Handled
            || !comp.ActionEntities.TryGetValue("ActionVampireCloakOfDarkness", out var actionEntity)
            || !TryComp<UmbraeComponent>(uid, out var umbrae)
            || !HasComp<UmbraeComponent>(uid))
            return;

        if (umbrae.CloakOfDarknessActive)
        {
            DeactivateCloakOfDarkness(uid, umbrae);
            _popup.PopupEntity(Loc.GetString("action-vampire-cloak-of-darkness-stop"), uid, uid);
            _audio.PlayPvs(args.Sound, uid);
        }
        else
        {
            if (HasComp<OnFireComponent>(uid))
            {
                _popup.PopupEntity(Loc.GetString("action-vampire-cloak-of-darkness-fire"), uid, uid, PopupType.SmallCaution);
                return;
            }

            ActivateCloakOfDarkness(uid, umbrae);
            _popup.PopupEntity(Loc.GetString("action-vampire-cloak-of-darkness-start"), uid, uid);
            _audio.PlayPvs(args.Sound, uid);
        }

        if (_actions.GetAction(actionEntity) is { } action)
            _actions.SetToggled(action.AsNullable(), umbrae.CloakOfDarknessActive);

        args.Handled = true;
    }

    private void ActivateCloakOfDarkness(EntityUid uid, UmbraeComponent comp)
    {
        comp.HadLightDetection = HasComp<LightDetectionComponent>(uid);
        EnsureComp<LightDetectionComponent>(uid);

        comp.CloakOfDarknessActive = true;
        Dirty(uid, comp);

        var stealth = EnsureComp<StealthComponent>(uid);
        _stealth.SetEnabled(uid, true, stealth);
        _stealth.SetVisibility(uid, GetCloakOfDarknessVisibility(uid, Transform(uid), comp), stealth);
        _movement.RefreshMovementSpeedModifiers(uid);
    }

    private void DeactivateCloakOfDarkness(EntityUid uid, UmbraeComponent comp)
    {
        comp.CloakOfDarknessActive = false;

        if (!comp.HadLightDetection)
            RemComp<LightDetectionComponent>(uid);

        comp.HadLightDetection = false;
        Dirty(uid, comp);

        RemComp<StealthComponent>(uid);
        _movement.RefreshMovementSpeedModifiers(uid);
    }

    private void OnCloakRefreshMovementSpeed(EntityUid uid, UmbraeComponent comp, RefreshMovementSpeedModifiersEvent args)
    {
        if (comp.CloakOfDarknessActive)
            args.ModifySpeed(comp.CloakSpeedMultiplier);
    }

    private void OnUmbraeDamageChanged(EntityUid uid, UmbraeComponent comp, ref BeforeDamageChangedEvent args)
    {
        if (!comp.CloakOfDarknessActive)
            return;

        foreach (var key in args.Damage.DamageDict.Keys.ToArray())
        {
            if (key is not ("Heat" or "Shock"))
                continue;

            var value = args.Damage.DamageDict[key];
            if (value > 0)
                args.Damage.DamageDict[key] = value * comp.CloakBurnVulnerability;
        }
    }

    private void OnUmbralSight(EntityUid uid, VampireComponent comp, ref VampireUmbralSightActionEvent args)
    {
        if (args.Handled || !TryComp<UmbraeComponent>(uid, out var umbrae))
            return;

        if (!comp.FullPower)
        {
            _popup.PopupEntity(Loc.GetString("action-vampire-not-enough-power"), uid, uid);
            args.Handled = true;
            return;
        }

        umbrae.UmbralSightActive = !umbrae.UmbralSightActive;
        Dirty(uid, umbrae);

        _eye.SetDrawFov(uid, !umbrae.UmbralSightActive);

        if (umbrae.UmbralSightActive)
            EnsureComp<ExamineThroughWallsComponent>(uid);
        else
            RemComp<ExamineThroughWallsComponent>(uid);

        if (_actions.GetAction(args.Action.Owner) is { } action)
            _actions.SetToggled(action.AsNullable(), umbrae.UmbralSightActive);

        _popup.PopupEntity(
            Loc.GetString(umbrae.UmbralSightActive
                ? "action-vampire-umbral-sight-start"
                : "action-vampire-umbral-sight-stop"),
            uid,
            uid);

        args.Handled = true;
    }

    private float GetCloakOfDarknessVisibility(EntityUid uid, TransformComponent xform, UmbraeComponent comp)
    {
        var range = comp.CloakOfDarknessRevealRange;
        var proximityVis = comp.CloakOfDarknessMinVisibility;

        if (range > 0f)
        {
            var center = _transform.GetWorldPosition(xform);
            var closest = range;

            foreach (var ent in _lookup.GetEntitiesInRange(xform.Coordinates, range))
            {
                if (ent == uid)
                    continue;

                if (!HasComp<HumanoidAppearanceComponent>(ent) || HasComp<VampireComponent>(ent))
                    continue;

                if (TryComp<MobStateComponent>(ent, out var mob)
                    && mob.CurrentState == MobState.Dead)
                    continue;

                var targetPos = _transform.GetWorldPosition(Transform(ent));
                var dist = (targetPos - center).Length();

                if (dist < closest)
                    closest = dist;
            }

            if (closest < range)
            {
                var t = 1f - Math.Clamp(closest / range, 0f, 1f);
                proximityVis = comp.CloakOfDarknessMinVisibility
                               + ((comp.CloakOfDarknessMaxVisibility - comp.CloakOfDarknessMinVisibility) * t);
            }
        }

        if (TryComp<LightDetectionComponent>(uid, out var lightDetection) && lightDetection.CurrentLightLevel > 0f)
        {
            var lightFactor = Math.Clamp(lightDetection.CurrentLightLevel / 1.5f, 0f, 1f);
            var lightVis = comp.CloakOfDarknessMinVisibility
                           + ((comp.CloakOfDarknessMaxVisibility - comp.CloakOfDarknessMinVisibility) * lightFactor);
            return Math.Max(proximityVis, lightVis);
        }

        return proximityVis;
    }

    private void OnShadowSnare(EntityUid uid, VampireComponent comp, ref VampireShadowSnareActionEvent args)
    {
        if (args.Handled
            || !TryComp<UmbraeComponent>(uid, out var umbrae)
            || !HasComp<UmbraeComponent>(uid))
            return;

        var target = args.Target;
        var curXform = Transform(uid);
        if (curXform.MapID != _transform.GetMapId(target)
            || !_transform.GetGrid(target).HasValue)
            return;

        if (!_vampire.IsValidTile(target))
        {
            _popup.PopupEntity(Loc.GetString("action-vampire-shadow-snare-wrong-place"), uid, uid);
            return;
        }

        if (!_vampire.CheckAndConsumeBloodCost(uid, comp, args.Action.Owner))
            return;

        umbrae.PlacedSnares.RemoveAll(e => !Exists(e));

        if (umbrae.PlacedSnares.Count >= umbrae.MaxSnares)
        {
            var oldestSnare = umbrae.PlacedSnares[0];
            umbrae.PlacedSnares.RemoveAt(0);
            if (Exists(oldestSnare))
            {
                QueueDel(oldestSnare);
                _popup.PopupEntity(Loc.GetString("vampire-shadow-snare-oldest-removed"), uid, uid);
            }
        }

        var snare = EntityManager.SpawnEntity(args.SnarePrototype, target);
        umbrae.PlacedSnares.Add(snare);
        Dirty(uid, umbrae);

        _popup.PopupEntity(Loc.GetString("action-vampire-shadow-snare-placed"), uid, uid);
        args.Handled = true;
    }

    private void OnDarkPassage(EntityUid uid, VampireComponent comp, ref VampireDarkPassageActionEvent args)
    {
        if (args.Handled
            || !HasComp<UmbraeComponent>(uid))
            return;

        var target = args.Target;
        var curXform = Transform(uid);
        if (curXform.MapID != _transform.GetMapId(target)
            || !_transform.GetGrid(target).HasValue)
            return;

        if (!_vampire.IsValidTile(target)
            || (!comp.FullPower
                && !_interaction.InRangeUnobstructed(uid, target, range: 100, collisionMask: CollisionGroup.Impassable, popup: false)))
        {
            _popup.PopupEntity(Loc.GetString("action-vampire-dark-passage-wrong-place"), uid, uid);
            return;
        }

        if (!_vampire.CheckAndConsumeBloodCost(uid, comp, args.Action.Owner))
            return;

        EntityManager.SpawnEntity(args.MistInPrototype, curXform.Coordinates);

        _transform.SetCoordinates(uid, target);
        _transform.AttachToGridOrMap(uid, curXform);

        EntityManager.SpawnEntity(args.MistOutPrototype, target);

        _popup.PopupEntity(Loc.GetString("action-vampire-dark-passage-activated"), uid, uid);
        _audio.PlayPvs(args.Sound, uid, AudioParams.Default.WithVolume(-1f));
        args.Handled = true;
    }

    private void OnExtinguish(EntityUid uid, VampireComponent comp, ref VampireExtinguishActionEvent args)
    {
        if (args.Handled
            || !comp.ActionEntities.TryGetValue("ActionVampireExtinguish", out var actionEntity)
            || !HasComp<UmbraeComponent>(uid)
            || !_vampire.CheckAndConsumeBloodCost(uid, comp, actionEntity))
            return;

        var center = Transform(uid).Coordinates;

        var toProcess = _lookup.GetEntitiesInRange(center, args.Radius);
        var count = 0;
        var processed = new HashSet<EntityUid>();
        foreach (var ent in toProcess)
        {
            if (ent == uid)
                continue;

            if (processed.Add(ent) && TryExtinguishLightEntity(ent))
                count++;

            if (HasComp<HumanoidAppearanceComponent>(ent))
            {
                foreach (var item in _inventory.GetHandOrInventoryEntities(ent))
                {
                    if (processed.Add(item) && TryExtinguishLightEntity(item))
                        count++;
                }
            }
        }

        if (count > 0 && args.BloodPerLight > 0)
        {
            var bloodGain = count * args.BloodPerLight;
            comp.DrunkBlood += bloodGain;
            comp.BloodFullness = MathF.Min(comp.MaxBloodFullness, comp.BloodFullness + bloodGain);
            Dirty(uid, comp);
            _alerts.ShowAlert(uid, "VampireBlood");
        }

        _popup.PopupEntity(Loc.GetString("action-vampire-extinguish-activated", ("count", count)), uid, uid);
        args.Handled = true;
    }

    private bool TryExtinguishLightEntity(EntityUid ent)
    {
        if (TryComp<PoweredLightComponent>(ent, out var light) && light.On)
        {
            _poweredLightSystem.TryDestroyBulb(ent, light);
            return true;
        }

        if (TryComp<HandheldLightComponent>(ent, out var handheld) && handheld.Activated)
        {
            _handheldLight.TurnOff((ent, handheld), makeNoise: false);
            return true;
        }

        if (TryComp<UnpoweredFlashlightComponent>(ent, out var unpowered) && unpowered.LightOn)
        {
            _unpoweredLight.SetLight((ent, unpowered), false, quiet: true);
            return true;
        }

        return false;
    }

    private void OnEternalDarkness(EntityUid uid, VampireComponent comp, ref VampireEternalDarknessActionEvent args)
    {
        if (args.Handled
            || !TryComp<UmbraeComponent>(uid, out var umbrae)
            || !HasComp<UmbraeComponent>(uid))
            return;

        if (!umbrae.EternalDarknessActive)
        {
            if (!comp.FullPower)
            {
                _popup.PopupEntity(Loc.GetString("action-vampire-not-enough-power"), uid, uid);
                args.Handled = true;
                return;
            }

            umbrae.EternalDarknessActive = true;
        }
        else
        {
            umbrae.EternalDarknessActive = false;
        }

        Dirty(uid, umbrae);

        if (_actions.GetAction(args.Action.Owner) is { } action)
            _actions.SetToggled(action.AsNullable(), umbrae.EternalDarknessActive);

        if (umbrae.EternalDarknessActive)
        {
            _popup.PopupEntity(Loc.GetString("action-vampire-eternal-darkness-start"), uid, uid);
            umbrae.EternalDarknessLoopId++;
            if (umbrae.EternalDarknessAuraEntity == null || !Exists(umbrae.EternalDarknessAuraEntity))
            {
                var aura = Spawn(args.AuraPrototype, Transform(uid).Coordinates);
                umbrae.EternalDarknessAuraEntity = aura;
                _transform.SetParent(aura, uid);
            }

            StartEternalDarknessLoop(uid, args.MaxTicks, 0, args.BloodPerTick, args.TempDropInterval, args.FreezeRadius, args.TargetFreezeTemp,
                args.TempDropPerInterval);
        }
        else
        {
            _popup.PopupEntity(Loc.GetString("action-vampire-eternal-darkness-stop"), uid, uid);
            if (umbrae.EternalDarknessAuraEntity != null && Exists(umbrae.EternalDarknessAuraEntity))
                QueueDel(umbrae.EternalDarknessAuraEntity.Value);
            umbrae.EternalDarknessAuraEntity = null;
        }

        args.Handled = true;
    }

    private void StartEternalDarknessLoop(EntityUid uid,
        int maxTicks,
        int tick,
        int bloodPerTick,
        int dropInterval,
        float freezeRadius,
        float targetTemp,
        float tempDrop)
    {
        if (!Exists(uid)
            || !TryComp<VampireComponent>(uid, out var comp)
            || !TryComp<UmbraeComponent>(uid, out var umbrae)
            || !umbrae.EternalDarknessActive)
            return;

        if (tick >= maxTicks)
        {
            DeactivateEternalDarkness(uid, comp, umbrae, Loc.GetString("action-vampire-eternal-darkness-stop"));
            return;
        }

        if (!ValidateEternalDarknessConditions(uid, comp, umbrae)
            || !ConsumeEternalDarknessBlood(uid, comp, umbrae, bloodPerTick))
            return;

        ProcessEternalDarknessEffects(uid, tick, dropInterval, freezeRadius, targetTemp, tempDrop);
        ScheduleNextEternalDarknessTick(uid, umbrae, maxTicks, tick, bloodPerTick, dropInterval, freezeRadius, targetTemp, tempDrop);
    }

    private bool ValidateEternalDarknessConditions(EntityUid uid, VampireComponent comp, UmbraeComponent umbrae)
    {
        if (TryComp<MobStateComponent>(uid, out var mob) && mob.CurrentState == Shared.Mobs.MobState.Dead)
        {
            DeactivateEternalDarkness(uid, comp, umbrae);
            return false;
        }

        return true;
    }

    private bool ConsumeEternalDarknessBlood(EntityUid uid, VampireComponent comp, UmbraeComponent umbrae, int bloodPerTick)
    {
        if (comp.DrunkBlood < bloodPerTick)
        {
            DeactivateEternalDarkness(uid, comp, umbrae, Loc.GetString("action-vampire-eternal-darkness-not-enough-blood"));
            return false;
        }

        comp.DrunkBlood -= bloodPerTick;
        Dirty(uid, comp);
        _alerts.ShowAlert(uid, "VampireBlood");
        return true;
    }

    private void DeactivateEternalDarkness(EntityUid uid, VampireComponent comp, UmbraeComponent umbrae, string? message = null)
    {
        umbrae.EternalDarknessActive = false;
        umbrae.EternalDarknessLoopId++;

        if (umbrae.EternalDarknessAuraEntity != null && Exists(umbrae.EternalDarknessAuraEntity))
            QueueDel(umbrae.EternalDarknessAuraEntity.Value);

        umbrae.EternalDarknessAuraEntity = null;

        if (comp.ActionEntities.TryGetValue("ActionVampireEternalDarkness", out var actionEntity) && _actions.GetAction(actionEntity) is { } action)
            _actions.SetToggled(action.AsNullable(), false);

        if (message != null)
            _popup.PopupEntity(message, uid, uid);

        Dirty(uid, umbrae);
    }

    private void OnAmmoShot(EntityUid shooter, MobStateComponent mobState, AmmoShotUserEvent args)
    {
        if (args.FiredProjectiles == null || args.FiredProjectiles.Count == 0)
            return;

        var shooterCoords = _transform.GetMapCoordinates(shooter);
        float? multiplier = null;

        var query = EntityQueryEnumerator<UmbraeComponent, VampireComponent, TransformComponent>();
        while (query.MoveNext(out EntityUid _, out var umbrae, out var vampire, out var vampXform))
        {
            if (!umbrae.EternalDarknessActive || vampXform.MapID != shooterCoords.MapId)
                continue;

            var radius = 8f;
            var dmgMult = 0.5f;
            if (vampire.ActionEntities.TryGetValue("ActionVampireEternalDarkness", out var actionEnt)
                && _actions.GetEvent(actionEnt) is VampireEternalDarknessActionEvent darknessEv)
            {
                radius = darknessEv.LaserSuppressRadius;
                dmgMult = darknessEv.LaserDamageMultiplier;
            }

            var vampPos = _transform.GetWorldPosition(vampXform);
            if ((vampPos - shooterCoords.Position).Length() <= radius)
                multiplier = multiplier == null ? dmgMult : Math.Min(multiplier.Value, dmgMult);
        }

        if (multiplier == null)
            return;

        foreach (var proj in args.FiredProjectiles)
        {
            if (!HasComp<ReflectiveComponent>(proj) || !TryComp<ProjectileComponent>(proj, out var projComp))
                continue;

            projComp.Damage *= multiplier.Value;
        }
    }

    private void ProcessEternalDarknessEffects(EntityUid uid,
        int tick,
        int dropInterval,
        float freezeRadius,
        float targetTemp,
        float tempDrop)
    {
        var vampXform = Transform(uid);
        var center = _transform.GetWorldPosition(vampXform);

        var doCoolingThisTick = (tick % dropInterval) == 0;
        if (doCoolingThisTick)
            ProcessTemperatureEffects(uid, vampXform, center, freezeRadius, targetTemp, tempDrop);
    }

    private void ProcessTemperatureEffects(EntityUid uid,
        TransformComponent vampXform,
        Vector2 center,
        float freezeRadius,
        float targetTemp,
        float tempDrop)
    {
        foreach (var ent in _lookup.GetEntitiesInRange(vampXform.Coordinates, freezeRadius))
        {
            if (ent == uid || !HasComp<HumanoidAppearanceComponent>(ent) || HasComp<VampireComponent>(ent))
                continue;

            if (!TryComp<TemperatureComponent>(ent, out var temp))
                continue;

            var targetXform = Transform(ent);
            var distance = (_transform.GetWorldPosition(targetXform) - center).Length();

            if (distance > freezeRadius || temp.CurrentTemperature <= targetTemp)
                continue;

            var remaining = temp.CurrentTemperature - targetTemp;
            var drop = Math.Min(tempDrop, remaining);

            _temperatureSystem.ForceChangeTemperature(ent, temp.CurrentTemperature - drop, temp);
        }
    }

    private void ScheduleNextEternalDarknessTick(EntityUid uid,
        UmbraeComponent umbrae,
        int maxTicks,
        int tick,
        int bloodPerTick,
        int dropInterval,
        float freezeRadius,
        float targetTemp,
        float tempDrop)
    {
        var expectedLoopId = umbrae.EternalDarknessLoopId;
        Timer.Spawn(TimeSpan.FromSeconds(1), () =>
        {
            if (!Exists(uid) || !TryComp<UmbraeComponent>(uid, out var c2))
                return;

            if (!c2.EternalDarknessActive || c2.EternalDarknessLoopId != expectedLoopId)
                return;

            StartEternalDarknessLoop(uid, maxTicks, tick + 1, bloodPerTick, dropInterval, freezeRadius, targetTemp, tempDrop);
        });
    }

    private void OnShadowAnchor(EntityUid uid, VampireComponent comp, ref VampireShadowAnchorActionEvent args)
    {
        if (args.Handled
            || !TryComp<UmbraeComponent>(uid, out var umbrae)
            || !HasComp<UmbraeComponent>(uid))
            return;

        if (umbrae.SpawnedShadowAnchorBeacon != null)
        {
            if (Exists(umbrae.SpawnedShadowAnchorBeacon))
            {
                ReturnToShadowAnchor(uid, umbrae);
                args.Handled = true;
                return;
            }

            umbrae.SpawnedShadowAnchorBeacon = null;
            Dirty(uid, umbrae);
        }

        if (umbrae.ShadowAnchorPlacementInProgress)
        {
            args.Handled = true;
            return;
        }

        if (!TryComp<VampireActionComponent>(args.Action.Owner, out var vac))
            return;

        if (comp.TotalBlood < vac.BloodToUnlock)
            return;

        var bloodCost = (int)vac.BloodCost;
        if (bloodCost > 0 && comp.DrunkBlood < bloodCost)
        {
            _popup.PopupEntity(Loc.GetString("vampire-not-enough-blood"), uid, uid);
            return;
        }

        var pressedCoords = Transform(uid).Coordinates;
        var tileCoords = pressedCoords.WithPosition(pressedCoords.Position.Floored() + new Vector2(0.5f, 0.5f));

        var ev = new VampireShadowAnchorDoAfterEvent(GetNetCoordinates(tileCoords), args.BeaconPrototype, bloodCost, args.AutoReturnDelay);
        var doAfter = new DoAfterArgs(EntityManager, uid, args.PlaceDelay, ev, uid)
        {
            DistanceThreshold = null,
            BreakOnDamage = false,
            BreakOnMove = false,
            RequireCanInteract = false,
            BlockDuplicate = true,
            CancelDuplicate = true
        };

        umbrae.ShadowAnchorPlacementInProgress = true;

        if (!_doAfter.TryStartDoAfter(doAfter))
        {
            umbrae.ShadowAnchorPlacementInProgress = false;
            return;
        }

        args.Handled = true;
    }

    private void OnShadowAnchorDoAfter(EntityUid uid, VampireComponent comp, ref VampireShadowAnchorDoAfterEvent args)
    {
        if (!TryComp<UmbraeComponent>(uid, out var umbrae))
            return;

        umbrae.ShadowAnchorPlacementInProgress = false;

        if (args.Handled || args.Cancelled)
            return;

        if (!HasComp<UmbraeComponent>(uid))
            return;

        if (TryComp<MobStateComponent>(uid, out var mobState) && mobState.CurrentState != MobState.Alive)
            return;

        if (!_vampire.CheckAndConsumeBloodCost(uid, comp, null, args.BloodCost))
            return;

        if (umbrae.SpawnedShadowAnchorBeacon != null && Exists(umbrae.SpawnedShadowAnchorBeacon))
            return;

        var coords = GetCoordinates(args.TargetCoordinates);
        var newBeacon = EntityManager.SpawnEntity(args.BeaconPrototype, coords);
        umbrae.SpawnedShadowAnchorBeacon = newBeacon;
        umbrae.ShadowAnchorLoopId++;
        var expectedLoopId = umbrae.ShadowAnchorLoopId;
        Dirty(uid, umbrae);

        _popup.PopupEntity(Loc.GetString("action-vampire-shadow-anchor-installed"), uid, uid);

        // The same action is used to return, so let it be pressed right away. The cooldown starts after returning
        if (comp.ActionEntities.TryGetValue("ActionVampireShadowAnchor", out var actionEntity))
            _actions.ClearCooldown(actionEntity);

        Timer.Spawn(args.AutoReturnDelay, () => AutoReturnToShadowAnchor(uid, expectedLoopId));
    }

    private void AutoReturnToShadowAnchor(EntityUid uid, int expectedLoopId)
    {
        if (!Exists(uid) || !TryComp<UmbraeComponent>(uid, out var umbrae))
            return;

        if (umbrae.ShadowAnchorLoopId != expectedLoopId)
            return;

        if (umbrae.SpawnedShadowAnchorBeacon == null || !Exists(umbrae.SpawnedShadowAnchorBeacon))
        {
            umbrae.SpawnedShadowAnchorBeacon = null;
            Dirty(uid, umbrae);
            return;
        }

        var beacon = umbrae.SpawnedShadowAnchorBeacon.Value;
        var mapCoords = _transform.GetMapCoordinates(beacon);

        QueueDel(beacon);
        umbrae.SpawnedShadowAnchorBeacon = null;
        umbrae.ShadowAnchorLoopId++;
        Dirty(uid, umbrae);

        if (_vampire.TrySpawnStrippedIllusionClone(uid, mapCoords, out var clone))
        {
            EnsureComp<TimedDespawnComponent>(clone).Lifetime = 6f;
        }

        if (!umbrae.CloakOfDarknessActive)
        {
            var stealth = EnsureComp<StealthComponent>(uid);
            _stealth.SetEnabled(uid, true, stealth);
            _stealth.SetVisibility(uid, -1f, stealth);

            Timer.Spawn(TimeSpan.FromSeconds(4), () =>
            {
                if (Exists(uid) && (!TryComp<UmbraeComponent>(uid, out var u2) || !u2.CloakOfDarknessActive))
                    RemComp<StealthComponent>(uid);
            });
        }

        _popup.PopupEntity(Loc.GetString("action-vampire-shadow-anchor-fake-recall"), uid, uid);
    }

    private void ReturnToShadowAnchor(EntityUid uid, UmbraeComponent umbrae)
    {
        if (umbrae.SpawnedShadowAnchorBeacon == null || !Exists(umbrae.SpawnedShadowAnchorBeacon))
        {
            umbrae.SpawnedShadowAnchorBeacon = null;
            Dirty(uid, umbrae);
            return;
        }

        var beacon = umbrae.SpawnedShadowAnchorBeacon.Value;
        var coords = Transform(beacon).Coordinates;
        _transform.SetCoordinates(uid, coords);
        _transform.AttachToGridOrMap(uid, Transform(uid));

        QueueDel(beacon);
        umbrae.SpawnedShadowAnchorBeacon = null;
        umbrae.ShadowAnchorLoopId++;
        Dirty(uid, umbrae);

        _popup.PopupEntity(Loc.GetString("action-vampire-shadow-anchor-returned"), uid, uid);
    }

    private void OnShadowBoxing(EntityUid uid, VampireComponent comp, ref VampireShadowBoxingActionEvent args)
    {
        if (args.Handled
            || !comp.ActionEntities.TryGetValue("ActionVampireShadowBoxing", out var actionEntity)
            || !TryComp<UmbraeComponent>(uid, out var umbrae))
            return;

        if (!HasComp<UmbraeComponent>(uid))
            return;

        var target = args.Target;
        if (target == uid
            || !Exists(target)
            || !HasComp<HumanoidAppearanceComponent>(target)
            || !TryComp<DamageableComponent>(target, out _))
            return;

        if (HasComp<BibleUserComponent>(target) && comp.FullPower != true)
        {
            _popup.PopupEntity(Loc.GetString("vampire-target-protected-by-faith"), uid, uid, PopupType.MediumCaution);
            return;
        }

        var now = _timing.CurTime;
        var totalDuration = TimeSpan.FromSeconds(10);

        if (!umbrae.ShadowBoxingActive)
        {
            if (!_vampire.CheckAndConsumeBloodCost(uid, comp, actionEntity))
                return;

            umbrae.ShadowBoxingActive = true;
            umbrae.ShadowBoxingEndTime = now + totalDuration;
            _popup.PopupEntity(Loc.GetString("action-vampire-shadow-boxing-start"), uid, uid);
        }
        else
        {
            if (umbrae.ShadowBoxingEndTime.HasValue && now >= umbrae.ShadowBoxingEndTime.Value)
            {
                umbrae.ShadowBoxingActive = false;
                umbrae.ShadowBoxingTarget = null;
                umbrae.ShadowBoxingEndTime = null;
                umbrae.ShadowBoxingLoopRunning = false;
                Dirty(uid, umbrae);
                _popup.PopupEntity(Loc.GetString("action-vampire-shadow-boxing-stop"), uid, uid);
                return;
            }
        }

        umbrae.ShadowBoxingTarget = target;
        Dirty(uid, umbrae);

        var arguments = args;

        void TickLoop()
        {
            if (!Exists(uid) || !TryComp<UmbraeComponent>(uid, out var c) || !c.ShadowBoxingActive)
                return;

            if (TryComp<MobStateComponent>(uid, out var casterMob) && casterMob.CurrentState != MobState.Alive)
            {
                c.ShadowBoxingActive = false;
                c.ShadowBoxingTarget = null;
                c.ShadowBoxingEndTime = null;
                c.ShadowBoxingLoopRunning = false;
                Dirty(uid, c);
                return;
            }

            var currentNow = _timing.CurTime;
            if (!c.ShadowBoxingEndTime.HasValue || currentNow >= c.ShadowBoxingEndTime.Value)
            {
                c.ShadowBoxingActive = false;
                c.ShadowBoxingTarget = null;
                c.ShadowBoxingEndTime = null;
                c.ShadowBoxingLoopRunning = false;
                Dirty(uid, c);
                _popup.PopupEntity(Loc.GetString("action-vampire-shadow-boxing-ends"), uid, uid);
                return;
            }

            var tgt = c.ShadowBoxingTarget;
            if (tgt == null || !Exists(tgt.Value))
            {
                Timer.Spawn(arguments.Interval, TickLoop);
                return;
            }

            if (!TryComp<DamageableComponent>(tgt.Value, out _))
            {
                Timer.Spawn(arguments.Interval, TickLoop);
                return;
            }

            if (TryComp<MobStateComponent>(tgt.Value, out var mob) && mob.CurrentState == Shared.Mobs.MobState.Dead)
            {
                Timer.Spawn(arguments.Interval, TickLoop);
                return;
            }

            var casterXform = Transform(uid);
            var targetXform = Transform(tgt.Value);
            if (casterXform.MapID == targetXform.MapID)
            {
                var curDist = (_transform.GetWorldPosition(casterXform) - _transform.GetWorldPosition(targetXform)).Length();
                if (curDist <= arguments.Range)
                {
                    var spec = new DamageSpecifier(_proto.Index<DamageTypePrototype>(_bluntTypeId), FixedPoint2.New(arguments.BrutePerTick));
                    _damageableSystem.TryChangeDamage(tgt.Value, spec, true, origin: uid);
                    if (arguments.HitSound != null)
                        _audio.PlayPvs(arguments.HitSound, tgt.Value);
                    var punchEffect = Spawn("WeaponArcPunch", targetXform.Coordinates);
                    _transform.SetParent(punchEffect, tgt.Value);
                    RaiseNetworkEvent(new VampireShadowBoxingPunchEvent(GetNetEntity(uid), GetNetEntity(tgt.Value)));
                }
            }

            Timer.Spawn(arguments.Interval, TickLoop);
        }

        if (!umbrae.ShadowBoxingLoopRunning)
        {
            umbrae.ShadowBoxingLoopRunning = true;
            Timer.Spawn(TimeSpan.Zero, () =>
            {
                void WrappedTick()
                {
                    if (!Exists(uid) || !TryComp<UmbraeComponent>(uid, out var c) || !c.ShadowBoxingActive)
                    {
                        if (TryComp<UmbraeComponent>(uid, out var c2))
                            c2.ShadowBoxingLoopRunning = false;
                        return;
                    }

                    TickLoop();
                }

                WrappedTick();
            });
        }

        args.Handled = true;
    }
    private void OnFullPower(EntityUid uid, UmbraeComponent umbrae, VampireFullPowerAchievedEvent args)
    {
        _popup.PopupEntity(Loc.GetString("vampire-umbrae-full-power-fov"), uid, uid, PopupType.Large);
    }
}
