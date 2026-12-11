// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server.GameTicking.Rules;
using Content.Server._Reserve.Heretic.Components;
using Content.Server._Reserve.Heretic.Components.PathSpecific;
using Content.Server._Reserve.Heretic.Systems;
using Content.Server.Heretic.Components;
using Content.Server.Heretic.Components.PathSpecific;
using Content.Server.Heretic.EntitySystems.PathSpecific;
using Content.Shared.Heretic;
using Content.Goobstation.Shared.Teleportation.Components;
using Content.Goobstation.Shared.Teleportation.Systems;
using Content.Shared.Teleportation;
using Content.Server.Actions;
using Robust.Shared.Map;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Cloning;
using Content.Server.Hands.Systems;
using Content.Server.Polymorph.Systems;
using Content.Shared.Actions;
using Content.Shared.Body;
using Content.Shared.Damage.Systems;
using Content.Shared.Localizations;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.NPC.Systems;
using Content.Shared.Popups;
using Content.Server.Station.Systems;
using Content.Shared.Stunnable;
using Content.Shared.Weather;
using Content.Server.Heretic.EntitySystems;
using Content.Server._Reserve.Heretic.Systems.PathSpecific;
using Content.Shared._Reserve.Heretic.Events;
using Content.Shared._Shitcode.Heretic.Systems.Abilities;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Prototypes;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.Ghoul;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Rust;
using Content.Server.Body.Systems;
using Content.Shared.Damage.Components;
using Content.Shared.FixedPoint;
using Content.Goobstation.Shared.MartialArts.Components;
using Content.Server.Database.Migrations.Sqlite;
using Content.Shared.Chat;
using Content.Shared.Heretic.Components;
using Content.Shared.Movement.Pulling.Systems;
using Content.Shared.Movement.Systems;
using Content.Shared.Standing;
using Content.Shared._Starlight.CollectiveMind;
using Content.Shared.Body.Components;
using Content.Shared.Hands.Components;
using Content.Shared.Heretic.Prototypes;
using Content.Shared.Tag;
using Content.Shared.Temperature.Components;
using Robust.Server.Containers;

namespace Content.Server.Heretic.Abilities;

public sealed partial class HereticAbilitySystem : SharedHereticAbilitySystem
{
/* Reserve: removed
    // keeping track of all systems in a single file
    [Dependency] private readonly StoreSystem _store = default!;
    [Dependency] private readonly HandsSystem _hands = default!;
    [Dependency] private readonly ChatSystem _chat = default!;
    [Dependency] private readonly PolymorphSystem _poly = default!;
    [Dependency] private readonly MobStateSystem _mobstate = default!;
    [Dependency] private readonly FlammableSystem _flammable = default!;
    [Dependency] private readonly DamageableSystem _dmg = default!;
    [Dependency] private readonly SharedStaminaSystem _stam = default!;
    [Dependency] private readonly SharedAudioSystem _aud = default!;
    [Dependency] private readonly FlashSystem _flash = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly SharedBodySystem _body = default!;
    // [Dependency] private readonly PhysicsSystem _phys = default!; // Reserve edit: Fix warnings
    [Dependency] private readonly SharedStunSystem _stun = default!;
    [Dependency] private readonly ThrowingSystem _throw = default!;
    [Dependency] private readonly SharedUserInterfaceSystem _ui = default!;
    [Dependency] private readonly StationSystem _station = default!;
    [Dependency] private readonly SharedMapSystem _mapSystem = default!;
    [Dependency] private readonly ITileDefinitionManager _tileDefinitionManager = default!;
    [Dependency] private readonly IComponentFactory _compFactory = default!;
    [Dependency] private readonly ProtectiveBladeSystem _pblade = default!;
    [Dependency] private readonly StatusEffectsSystem _statusEffect = default!;
    [Dependency] private readonly Content.Shared.StatusEffectNew.StatusEffectsSystem _statusNew = default!;
    [Dependency] private readonly BloodstreamSystem _blood = default!;
    [Dependency] private readonly SharedSolutionContainerSystem _solution = default!;
    [Dependency] private readonly ContainerSystem _container = default!;
    [Dependency] private readonly TemperatureSystem _temperature = default!;
    [Dependency] private readonly TagSystem _tag = default!;
    [Dependency] private readonly AppearanceSystem _appearance = default!;
    [Dependency] private readonly GunSystem _gun = default!;
    [Dependency] private readonly RespiratorSystem _respirator = default!;
    [Dependency] private readonly StandingStateSystem _standing = default!;
    [Dependency] private readonly PullingSystem _pulling = default!;
    [Dependency] private readonly MansusGraspSystem _mansusGrasp = default!;
    [Dependency] private readonly ActionsSystem _actions = default!;
    [Dependency] private readonly NpcFactionSystem _npcFaction = default!;
    [Dependency] private readonly PvsOverrideSystem _pvs = default!;
    [Dependency] private readonly CloningSystem _cloning = default!;
    [Dependency] private readonly MovementSpeedModifierSystem _modifier = default!;
*/
    #region Dependencies // Reserve: Trauma heretic

/* Reserve: removed
    private static readonly ProtoId<HereticRitualPrototype> BladeBladeRitual = "BladeBlade";
*/
    // Reserve start: Trauma heretic
    [Dependency] private HandsSystem _hands = default!;
    [Dependency] private PolymorphSystem _poly = default!;
    [Dependency] private MobStateSystem _mobstate = default!;
    [Dependency] private FlammableSystem _flammable = default!;
    [Dependency] private DamageableSystem _dmg = default!;
    [Dependency] private SharedStaminaSystem _stam = default!;
    [Dependency] private SharedAudioSystem _aud = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private BodySystem _body = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private StationSystem _station = default!;
    [Dependency] private ActionsSystem _actions = default!;
    [Dependency] private NpcFactionSystem _npcFaction = default!;
    [Dependency] private CloningSystem _cloning = default!;
    [Dependency] private SharedWeatherSystem _weather = default!;
    [Dependency] private AtmosphereSystem _atmos = default!;
    [Dependency] private ActionContainerSystem _actionContainer = default!;
    [Dependency] private BladeArenaSystem _arena = default!;
    [Dependency] private HereticSystem _heretic = default!;
    [Dependency] private TeleportSystem _teleport = default!;
    [Dependency] private SharedRandomTeleportSystem _randomTeleport = default!;
    // Reserve end

/* Reserve: removed
    private const float LeechingWalkUpdateInterval = 1f;
    private float _accumulator;
*/
    #endregion // Reserve: Trauma heretic

/* Reserve: removed
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<EventHereticOpenStore>(OnStore);
        SubscribeLocalEvent<EventHereticMansusGrasp>(OnMansusGrasp);

        SubscribeLocalEvent<EventHereticLivingHeart>(OnLivingHeart);
        SubscribeLocalEvent<EventHereticLivingHeartActivate>(OnLivingHeartActivate);

        SubscribeLocalEvent<EventHereticMansusLink>(OnMansusLink);
        SubscribeLocalEvent<HereticMansusLinkDoAfter>(OnMansusLinkDoafter);

        SubscribeLock();
    }

    public override void InvokeTouchSpell<T>(Entity<T> ent, EntityUid user)
    {
        base.InvokeTouchSpell(ent, user);

        _chat.TrySendInGameICMessage(user, Loc.GetString(ent.Comp.Speech), InGameICChatType.Speak, false);

        if (Exists(ent.Comp.Action))
            _actions.SetCooldown(ent.Comp.Action.Value, ent.Comp.Cooldown);

        QueueDel(ent);
    }

    protected override void SpeakAbility(EntityUid ent, HereticActionComponent actionComp)
    {
        // shout the spell out
        if (!string.IsNullOrWhiteSpace(actionComp.MessageLoc))
            _chat.TrySendInGameICMessage(ent, Loc.GetString(actionComp.MessageLoc!), InGameICChatType.Speak, false);
    }

    private void OnStore(EventHereticOpenStore args)
    {
        if (!TryUseAbility(args))
            return;

        if (!Heretic.TryGetHereticComponent(args.Performer, out _, out var ent))
            return;

        if (!TryComp<StoreComponent>(ent, out var store))
            return;

        _store.ToggleUi(args.Performer, ent, store);
    }
    private void OnMansusGrasp(EventHereticMansusGrasp args)
    {
        if (!TryUseAbility(args, false))
            return;

        if (!Heretic.TryGetHereticComponent(args.Performer, out var heretic, out var ent))
            return;

        var uid = args.Performer;

        if (!TryComp<HandsComponent>(uid, out var handsComp))
            return;

        if (heretic.MansusGraspAction != EntityUid.Invalid)
        {
            foreach (var item in _hands.EnumerateHeld((uid, handsComp)))
            {
                if (HasComp<MansusGraspComponent>(item))
                    QueueDel(item);
            }
            heretic.MansusGraspAction = EntityUid.Invalid;
            return;
        }

        if (!_hands.TryGetEmptyHand((uid, handsComp), out var emptyHand))
        {
            // Empowered blades - infuse all of our blades that are currently in our inventory
            if (heretic is not { CurrentPath: "Blade", PathStage: >= 7 })
                return;

            if (!InfuseOurBlades())
                return;

            _actions.SetCooldown(args.Action.Owner, MansusGraspSystem.DefaultCooldown);
            _mansusGrasp.InvokeGrasp(uid, null);

            return;
        }

        var st = Spawn(GetMansusGraspProto((ent, heretic)), Transform(uid).Coordinates);

        if (!_hands.TryPickup(uid, st, emptyHand, animate: false, handsComp: handsComp))
        {
            Popup.PopupEntity(Loc.GetString("heretic-ability-fail"), uid, uid);
            QueueDel(st);
            return;
        }

        heretic.MansusGraspAction = args.Action.Owner;
        args.Handled = true;

        return;

        bool InfuseOurBlades()
        {
            if (!heretic.LimitedTransmutations.TryGetValue(BladeBladeRitual, out var blades))
                return false;

            var xformQuery = GetEntityQuery<TransformComponent>();
            var containerEnt = uid;
            if (_container.TryGetOuterContainer(uid, xformQuery.Comp(uid), out var container, xformQuery))
                containerEnt = container.Owner;

            var success = false;
            foreach (var blade in blades)
            {
                if (!EntityManager.EntityExists(blade))
                    continue;

                var hereticBladeTag = "HereticBladeBlade";  // Reserve edit: Fix warnings
                if (!_tag.HasTag(blade, hereticBladeTag))  // Reserve edit: Fix warnings
                    continue;

                if (TryComp(blade, out MansusInfusedComponent? infused) &&
                    infused.AvailableCharges >= infused.MaxCharges)
                    continue;

                if (!_container.TryGetOuterContainer(blade, xformQuery.Comp(blade), out var bladeContainer, xformQuery))
                    continue;

                if (bladeContainer.Owner != containerEnt)
                    continue;

                var newInfused = EnsureComp<MansusInfusedComponent>(blade);
                newInfused.AvailableCharges = newInfused.MaxCharges;
                success = true;
            }

            return success;
        }
    }

    private string GetMansusGraspProto(Entity<HereticComponent> ent)
    {
        if (ent.Comp is { CurrentPath: "Rust", PathStage: >= 2 })
            return "TouchSpellMansusRust";

        return "TouchSpellMansus";
    }

*/
    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnLivingHeart(EventHereticLivingHeart args)
    {
        if (!TryUseAbility(args))
            return;

        if (!Heretic.TryGetHereticComponent(args.Performer, out var heretic, out var mind))
            return;

        if (!TryComp<UserInterfaceComponent>(mind, out var uic))
            return;

        _heretic.UpdateHereticTargets((mind, heretic)); // Reserve: Trauma heretic
        var uid = args.Performer;

        if (heretic.SacrificeTargets.Count == 0)
        {
            Popup.PopupEntity(Loc.GetString("heretic-livingheart-notargets"), uid, uid);
            return;
        }

        _ui.OpenUi((mind, uic), HereticLivingHeartKey.Key, uid);
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnLivingHeartActivate(EventHereticLivingHeartActivate args)
    {
        string loc;

/* Reserve: removed
        var target = GetEntity(args.Target);
        if (target == null)
*/
        // Reserve start: Trauma heretic
        if (!Heretic.TryGetHereticComponent(args.Actor, out var heretic, out _))
            return;

        if (heretic.SacrificeTargets.All(x => x.Entity != args.Target))
            return;

        if (!TryGetEntity(args.Target, out var target))
        // Reserve end
            return;

        if (!TryComp<MobStateComponent>(target, out var mobstate))
            return;

        var uid = args.Actor;

        var state = mobstate.CurrentState;
        var locstate = state.ToString().ToLower();

        var ourMapCoords = _transform.GetMapCoordinates(uid);
        var targetMapCoords = _transform.GetMapCoordinates(target.Value);

        if (_map.IsPaused(targetMapCoords.MapId))
            loc = Loc.GetString("heretic-livingheart-unknown");
        else if (targetMapCoords.MapId != ourMapCoords.MapId)
            loc = Loc.GetString("heretic-livingheart-faraway", ("state", locstate));
        else
        {
            var targetStation = _station.GetOwningStation(target);
            var ownStation = _station.GetOwningStation(uid);

            var isOnStation = targetStation != null && targetStation == ownStation;

            var ang = Angle.Zero;
/* Reserve: removed
            if (_mapSystem.TryFindGridAt(_transform.GetMapCoordinates(Transform(uid)), out var grid, out var _))
*/
            if (_map.TryFindGridAt(_transform.GetMapCoordinates(Transform(uid)), out var grid, out _)) // Reserve: Trauma heretic
                ang = Transform(grid).LocalRotation;

            var vector = targetMapCoords.Position - ourMapCoords.Position;
            var direction = (vector.ToWorldAngle() - ang).GetDir();

            var locdir = ContentLocalizationManager.FormatDirection(direction).ToLower();

            loc = Loc.GetString(isOnStation ? "heretic-livingheart-onstation" : "heretic-livingheart-offstation",
                ("state", locstate),
                ("direction", locdir));
/* Reserve: removed

            var distance = vector.Length();

            if (isOnStation && distance <= 50f)
                _aud.PlayGlobal(new SoundPathSpecifier("/Audio/_Goobstation/Heretic/heartbeat.ogg"), target.Value, AudioParams.Default.WithVolume(-distance * 0.5f)); // steep dropoff so it's more impactful when they're close
*/
        }

        Popup.PopupEntity(loc, uid, uid, PopupType.Medium);
/* Reserve: removed
        _aud.PlayGlobal(new SoundPathSpecifier("/Audio/_Goobstation/Heretic/heartbeat.ogg"), uid, AudioParams.Default.WithVolume(-3f));
    }

    public static ProtoId<CollectiveMindPrototype> MansusLinkMind = "MansusLink";
    private void OnMansusLink(EventHereticMansusLink args)
    {
        if (!TryUseAbility(args))
            return;

        var ent = args.Performer;

        if (!HasComp<MindContainerComponent>(args.Target))
        {
            Popup.PopupEntity(Loc.GetString("heretic-manselink-fail-nomind"), ent, ent);
            return;
        }

        if (TryComp<CollectiveMindComponent>(args.Target, out var mind) && mind.Channels.Contains(MansusLinkMind))
        {
            Popup.PopupEntity(Loc.GetString("heretic-manselink-fail-exists"), ent, ent);
            return;
        }

        var dargs = new DoAfterArgs(EntityManager, ent, 5f, new HereticMansusLinkDoAfter(args.Target), ent, args.Target)
        {
            BreakOnDamage = true,
            BreakOnMove = true,
            BreakOnWeightlessMove = true,
            MultiplyDelay = false
        };
        Popup.PopupEntity(Loc.GetString("heretic-manselink-start"), ent, ent);
        Popup.PopupEntity(Loc.GetString("heretic-manselink-start-target"), args.Target, args.Target, PopupType.MediumCaution);
        DoAfter.TryStartDoAfter(dargs);
    }
    private void OnMansusLinkDoafter(HereticMansusLinkDoAfter args)
    {
        if (args.Cancelled)
            return;

        EnsureComp<CollectiveMindComponent>(args.Target).Channels.Add(MansusLinkMind);

        // this "* 1000f" (divided by 1000 in FlashSystem) is gonna age like fine wine :clueless:
        // updated: get upstream'ed you clanker
        _flash.Flash(args.Target, null, null, TimeSpan.FromSeconds(2f), 0f, false, true, stunDuration: TimeSpan.FromSeconds(1f));
    }

    private float GetFleshHealMultiplier(Entity<MartialArtModifiersComponent> ent)
    {
        var mult = 1f;
        const MartialArtModifierType type = MartialArtModifierType.Healing;
        foreach (var data in ent.Comp.Data.Where(x => (x.Type & type) != 0))
        {
            mult *= data.Multiplier;
        }

        foreach (var (_, limit) in ent.Comp.MinMaxModifiersMultipliers.Where(x => (x.Key & type) != 0))
        {
            mult = Math.Clamp(mult, limit.X, limit.Y);
        }

        return mult;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var bloodQuery = GetEntityQuery<BloodstreamComponent>();

        var fleshQuery = EntityQueryEnumerator<FleshPassiveComponent, MartialArtModifiersComponent, DamageableComponent>();
        while (fleshQuery.MoveNext(out var uid, out var flesh, out var modifiers, out var dmg))
        {
            flesh.Accumulator += frameTime;

            if (flesh.Accumulator < flesh.HealInterval)
                continue;

            flesh.Accumulator = 0f;

            var mult = GetFleshHealMultiplier((uid, modifiers));

            var realMult = mult - 1;

            if (realMult <= 0f)
                continue;

            var toHeal = -realMult * AllDamage;
            var boneHeal = -realMult * flesh.BoneHealMultiplier;
            var painHeal = -realMult * flesh.PainHealMultiplier;
            var woundHeal = -realMult * flesh.WoundHealMultiplier;
            var bloodHeal = realMult * flesh.BloodHealMultiplier;
            var bleedHeal = -realMult * flesh.BleedReductionMultiplier;

            IHateWoundMed((uid, dmg, null, null), toHeal, boneHeal, painHeal, woundHeal, bloodHeal, bleedHeal);
        }

        var rustChargeQuery = EntityQueryEnumerator<RustObjectsInRadiusComponent, TransformComponent>();
        while (rustChargeQuery.MoveNext(out var uid, out var rust, out var xform))
        {
            if (rust.NextRustTime > Timing.CurTime)
                continue;

            rust.NextRustTime = Timing.CurTime + rust.RustPeriod;
            RustObjectsInRadius(_transform.GetMapCoordinates(uid, xform),
                rust.RustRadius,
                rust.TileRune,
                rust.LookupRange,
                rust.RustStrength);
        }

        var rustBringerQuery = EntityQueryEnumerator<RustbringerComponent, TransformComponent>();
        while (rustBringerQuery.MoveNext(out var rustBringer, out var xform))
        {
            rustBringer.Accumulator += frameTime;

            if (rustBringer.Accumulator < rustBringer.Delay)
                continue;

            rustBringer.Accumulator = 0f;

            if (!IsTileRust(xform.Coordinates, out _))
                continue;

            Spawn(rustBringer.Effect, xform.Coordinates);
        }

        _accumulator += frameTime;

        if (_accumulator < LeechingWalkUpdateInterval)
            return;

        _accumulator = 0f;

        var damageableQuery = GetEntityQuery<DamageableComponent>();
        var temperatureQuery = GetEntityQuery<TemperatureComponent>();
        var staminaQuery = GetEntityQuery<StaminaComponent>();
        var statusQuery = GetEntityQuery<StatusEffectsComponent>();
        var resiratorQuery = GetEntityQuery<RespiratorComponent>();
        var hereticQuery = GetEntityQuery<HereticComponent>();
        var ghoulQuery = GetEntityQuery<GhoulComponent>();

        var leechQuery = EntityQueryEnumerator<LeechingWalkComponent, MindContainerComponent, TransformComponent>();
        while (leechQuery.MoveNext(out var uid, out var leech, out var mindContainer, out var xform))
        {
            if (!IsTileRust(xform.Coordinates, out _))
                continue;

            damageableQuery.TryComp(uid, out var damageable);

            var multiplier = 2f;
            var boneHeal = FixedPoint2.Zero;
            var shouldHeal = true;
            if (hereticQuery.TryComp(mindContainer.Mind, out var heretic))
            {
                if (heretic.PathStage >= 7)
                {
                    if (heretic.Ascended)
                    {
                        multiplier = 5f;
                        if (resiratorQuery.TryComp(uid, out var respirator))
                        {
                            _respirator.UpdateSaturation(uid,
                                respirator.MaxSaturation - respirator.MinSaturation,
                                respirator);
                        }

                        if (damageable != null && damageable.TotalDamage < FixedPoint2.Epsilon)
                        {
                            _body.RestoreBody(uid);
                            shouldHeal = false;
                        }
                    }
                    else
                        multiplier = 3f;

                    boneHeal = leech.BoneHeal * multiplier;
                }
            }
            else if (ghoulQuery.HasComp(uid))
                multiplier = 3f;

            var otherHeal = boneHeal;

            RemCompDeferred<DelayedKnockdownComponent>(uid);

            var toHeal = leech.ToHeal * multiplier;

            if (shouldHeal && damageable != null)
            {
                IHateWoundMed((uid, damageable, null, null),
                    toHeal,
                    boneHeal,
                    otherHeal,
                    otherHeal,
                    leech.BloodHeal * multiplier,
                    null);
            }

            if (bloodQuery.TryComp(uid, out var blood))
                _blood.FlushChemicals((uid, blood), leech.ChemPurgeRate * multiplier, leech.ExcludedReagent);

            if (temperatureQuery.TryComp(uid, out var temperature))
                _temperature.ForceChangeTemperature(uid, leech.TargetTemperature, temperature);

            if (staminaQuery.TryComp(uid, out var stamina) && stamina.StaminaDamage > 0)
            {
                _stam.TakeStaminaDamage(uid,
                    -float.Min(leech.StaminaHeal * multiplier, stamina.StaminaDamage),
                    stamina,
                    visual: false);
            }

            if (statusQuery.TryComp(uid, out var status))
            {
                var reduction = leech.StunReduction * multiplier;
                _statusEffect.TryRemoveTime(uid, "Stun", reduction, status);
                _statusEffect.TryRemoveTime(uid, "KnockedDown", reduction, status);

                _statusEffect.TryRemoveStatusEffect(uid, "Pacified", status);
                _statusNew.TryRemoveStatusEffect(uid, SleepingSystem.StatusEffectForcedSleeping);
                _statusEffect.TryRemoveStatusEffect(uid, "SlowedDown", status);
                _statusEffect.TryRemoveStatusEffect(uid, "BlurryVision", status);
                _statusEffect.TryRemoveStatusEffect(uid, "TemporaryBlindness", status);
                _statusNew.TryRemoveStatusEffect(uid, "StatusEffectSeeingRainbow"); // Reserve edit: rainbow status effect migration
            }
        }
*/
        // Reserve start: Trauma heretic
        _aud.PlayPvs(new SoundPathSpecifier("/Audio/_Goobstation/Heretic/heartbeat.ogg"),
            uid,
            AudioParams.Default.WithVolume(-3f));
        // Reserve end
    }

    // Reserve start: teleport bridges to Goobstation.Shared
    public override bool CanTeleport(EntityUid user)
    {
        return _teleport.CanTeleport(user);
    }

    public override void TeleportEntity(EntityUid user,
        EntityCoordinates coords,
        SoundSpecifier? sound = null,
        EntityUid? source = null,
        bool force = false)
    {
        if (force)
        {
            _teleport.TeleportSingle(user, coords, source, force: true);
            if (sound != null)
                _aud.PlayPvs(sound, coords);
            return;
        }

        _teleport.Teleport(user, coords, sound, source);
    }

    public override void RandomTeleportEntity(EntityUid user, EntityUid blade, bool sound = true)
    {
        if (TryComp<RandomTeleportComponent>(blade, out var rtp))
            _randomTeleport.RandomTeleport(user, rtp, sound: sound, user: user);
    }

    public override bool HasRandomTeleport(EntityUid blade)
    {
        return HasComp<RandomTeleportComponent>(blade);
    }
    // Reserve end
}
