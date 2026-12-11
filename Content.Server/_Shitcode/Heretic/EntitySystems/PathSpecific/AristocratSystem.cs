// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Audio;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Content.Shared.Audio;
using Content.Shared.Coordinates.Helpers;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Doors.Components;
using Content.Shared.Effects;
using Content.Shared.Gravity;
using Content.Shared.Light.Components;
using Content.Shared.Light.EntitySystems;
using Content.Shared.Maps;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Content.Shared.StatusEffectNew;
using Content.Shared.Tag;
using Content.Shared.Weather;
using Content.Goobstation.Common.Atmos;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Void;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Random;
using Robust.Shared.Timing;

using System.Numerics;
using Robust.Shared.Prototypes;
using Content.Shared.Heretic;
using Content.Shared._Reserve.Heretic.Components.Ghoul;
using Content.Server.Heretic.EntitySystems;
using Content.Server._Goobstation.Heretic.EntitySystems.PathSpecific;

namespace Content.Server.Heretic.EntitySystems.PathSpecific;

// void path heretic exclusive
/* Reserve: removed
public sealed class AristocratSystem : EntitySystem
*/
public sealed partial class AristocratSystem : EntitySystem // Reserve: Trauma heretic
{
/* Reserve: removed
    [Dependency] private readonly TileSystem _tile = default!;
    [Dependency] private readonly IRobustRandom _rand = default!;
    [Dependency] private readonly IPrototypeManager _prot = default!;
    [Dependency] private readonly SharedMapSystem _mapSystem = default!;
    [Dependency] private readonly AtmosphereSystem _atmos = default!;
    [Dependency] private readonly EntityLookupSystem _lookup = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly VoidCurseSystem _voidcurse = default!;
    [Dependency] private readonly ServerGlobalSoundSystem _globalSound = default!;
    [Dependency] private readonly DamageableSystem _damage = default!;
    [Dependency] private readonly PoweredLightSystem _light = default!;
    [Dependency] private readonly FlammableSystem _flammable = default!;
    [Dependency] private readonly SharedWeatherSystem _weather = default!;
    [Dependency] private readonly TagSystem _tag = default!;
    [Dependency] private readonly TurfSystem _turf = default!;
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;
    [Dependency] private readonly SharedTransformSystem _xform = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedColorFlashEffectSystem _color = default!;
    [Dependency] private readonly StatusEffectsSystem _status = default!;
    [Dependency] private readonly StandingStateSystem _standing = default!;
    [Dependency] private readonly HereticSystem _heretic = default!;
*/
    // Reserve start: Trauma heretic
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _rand = default!;
    [Dependency] private IPrototypeManager _prot = default!;
    [Dependency] private AtmosphereSystem _atmos = default!;
    [Dependency] private TileSystem _tile = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private VoidCurseSystem _voidcurse = default!;
    [Dependency] private ServerGlobalSoundSystem _globalSound = default!;
    [Dependency] private DamageableSystem _damage = default!;
    [Dependency] private SharedPoweredLightSystem _light = default!;
    [Dependency] private FlammableSystem _flammable = default!;
    [Dependency] private SharedWeatherSystem _weather = default!;
    [Dependency] private TagSystem _tag = default!;
    [Dependency] private TurfSystem _turf = default!;
    [Dependency] private SharedTransformSystem _xform = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedColorFlashEffectSystem _color = default!;
    [Dependency] private StatusEffectsSystem _status = default!;
    [Dependency] private HereticSystem _heretic = default!;
    [Dependency] private MovementSpeedModifierSystem _movement = default!;
    [Dependency] private SharedGravitySystem _gravity = default!;
    [Dependency] private EntityQuery<AirlockComponent> _airlockQuery = default!;
    // Reserve end

    private static readonly EntProtoId IceTilePrototype = "IceCrust";
    // Reserve start: Trauma heretic
    private static readonly EntProtoId IceWallPrototype = "WallIce";
    private static readonly EntProtoId PressureImmunity = "StatusEffectPressureImmunity";
    // Reserve: no WeatherSnowfallMagic in Reserve
    // private static readonly EntProtoId SnowfallMagic = "WeatherSnowfallMagic";
    // Reserve end
    private static readonly ProtoId<ContentTileDefinition> SnowTilePrototype = "FloorAstroSnow";
/* Reserve: removed
    private static readonly EntProtoId IceWallPrototype = "WallIce";
*/
    // Reserve start: Trauma heretic
    private static readonly ProtoId<TagPrototype> Window = "Window";
    private static readonly ProtoId<TagPrototype> AirlockAssembly = "AirlockAssembly";
    // Reserve end

/* Reserve: removed
    private const float ConduitDelay = 2f;
*/
    // Reserve start: Trauma heretic
    private static readonly TimeSpan ConduitDelay = TimeSpan.FromSeconds(2);
    private TimeSpan _nextUpdate = TimeSpan.Zero;
    // Reserve end

/* Reserve: removed
    private float _accumulator;
*/
    // Reserve start: Trauma heretic
    private readonly HashSet<Entity<DamageableComponent>> _targets = new();
    private readonly HashSet<Entity<FreezableWallComponent>> _walls = new();
    private readonly HashSet<Entity<OnFireComponent>> _fires = new();
    // Reserve end

/* Reserve: removed
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<AristocratComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<AristocratComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<AristocratComponent, MobStateChangedEvent>(OnMobStateChange);
        SubscribeLocalEvent<AristocratComponent, HitScanReflectAttemptEvent>(OnReflectHitScan);

        SubscribeLocalEvent<VoidAscensionAuraComponent, StartCollideEvent>(OnStartCollide);
        SubscribeLocalEvent<VoidAscensionAuraComponent, EndCollideEvent>(OnEndCollide);

        SubscribeLocalEvent<AffectedByVoidAuraComponent, MoveEvent>(OnMove);
    }

    private void OnMove(Entity<AffectedByVoidAuraComponent> ent, ref MoveEvent args)
    {
        if (ent.Comp.Aura == EntityUid.Invalid || !TryComp(ent.Comp.Aura, out VoidAscensionAuraComponent? aura))
        {
            RemComp(ent, ent.Comp);
            return;
        }

        ProcessAura((ent.Comp.Aura, aura), ent, ent.Comp);
    }

    private void OnEndCollide(Entity<VoidAscensionAuraComponent> ent, ref EndCollideEvent args)
    {
        if (TerminatingOrDeleted(args.OtherEntity))
            return;

        if (!TryComp(args.OtherEntity, out AffectedByVoidAuraComponent? affected) ||
            !TryComp(args.OtherEntity, out PhysicsComponent? physics))
            return;

        if (affected.OldVelocity != null)
        {
            var velocity = physics.LinearVelocity.Normalized() * affected.OldVelocity.Value;
            _physics.SetLinearVelocity(args.OtherEntity, velocity, body: physics);
        }

        RemComp<HomingProjectileComponent>(args.OtherEntity);
        RemComp(args.OtherEntity, affected);
    }

    private void OnStartCollide(Entity<VoidAscensionAuraComponent> ent, ref StartCollideEvent args)
    {
        ProcessAura(ent, args.OtherEntity, physics: args.OtherBody);
    }

    private void ProcessAura(Entity<VoidAscensionAuraComponent> ent,
        EntityUid bullet,
        AffectedByVoidAuraComponent? affected = null,
        PhysicsComponent? physics = null)
    {
        if (!Resolve(bullet, ref physics, false))
            return;

        if (!TryComp(bullet, out ProjectileComponent? projectile))
            return;

        var xform = Transform(ent);
        var parent = xform.ParentUid;
        if (!TryComp(parent, out AristocratComponent? aristocrat))
            return;

        if (projectile.Shooter == parent)
            return;

        affected ??= EnsureComp<AffectedByVoidAuraComponent>(bullet);

        affected.Aura = ent;

        FreezeBullet((parent, aristocrat, null, null), (bullet, projectile, affected, physics));
    }

    private void OnReflectHitScan(Entity<AristocratComponent> ent, ref HitScanReflectAttemptEvent args)
    {
        args.Reflected = true;
    }

*/
    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnStartup(Entity<AristocratComponent> ent, ref ComponentStartup args)
    {
        // Reserve start: Trauma heretic
        if (!HasComp<MobStateComponent>(ent))
            return; // fuck off tests

        // Reserve end
        BeginWaltz(ent);
        DoVoidAnnounce(ent, "begin");
        // Reserve start: Trauma heretic
        _movement.RefreshWeightlessModifiers(ent.Owner);
        _gravity.RefreshWeightless(ent.Owner, true);
        // Reserve end
    }

    private bool CheckOtherAristocrats(Entity<AristocratComponent> ent)
    {
        var others = EntityQueryEnumerator<AristocratComponent, MobStateComponent>();
        while (others.MoveNext(out var other, out _, out var stateComp))
        {
            if (ent.Owner == other || stateComp.CurrentState == MobState.Dead)
                continue;

            return true;
        }

        return false;
    }

    private void DoVoidAnnounce(Entity<AristocratComponent> ent, string context)
    {
        if (CheckOtherAristocrats(ent))
            return;

        var xform = Transform(ent);

        var victims = EntityQueryEnumerator<ActorComponent, MobStateComponent>();
        while (victims.MoveNext(out var victim, out var actorComp, out var stateComp))
        {
            var xformVictim = Transform(victim);

            if (xformVictim.MapUid != xform.MapUid || stateComp.CurrentState == MobState.Dead ||
                ent.Owner ==
                victim) // DoVoidAnnounce doesn't happen when there's other (alive) ascended void heretics, so you only have to exclude the user
                continue;

            _popup.PopupEntity(Loc.GetString($"void-ascend-{context}"),
                victim,
                actorComp.PlayerSession,
                PopupType.LargeCaution);
        }
    }

    private void BeginWaltz(Entity<AristocratComponent> ent)
    {
        if (CheckOtherAristocrats(ent))
            return;

        _globalSound.DispatchStationEventMusic(ent,
            ent.Comp.VoidsEmbrace,
            StationEventMusicType.VoidAscended,
            AudioParams.Default.WithLoop(true));

        // the fog (snow) is coming
        var xform = Transform(ent);
        var snowfallMagic = "SnowfallMagic"; // Reserve: use Reserve SnowfallMagic weather
        _weather.SetWeather(xform.MapID, _prot.Index<WeatherPrototype>(snowfallMagic), null); // Reserve: Trauma heretic
    }

    private void EndWaltz(Entity<AristocratComponent> ent)
    {
        if (CheckOtherAristocrats(ent))
            return;

        _globalSound.StopStationEventMusic(ent, StationEventMusicType.VoidAscended);

        _weather.SetWeather(Transform(ent).MapID, null, null); // Reserve: Trauma heretic
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnMobStateChange(Entity<AristocratComponent> ent, ref MobStateChangedEvent args)
    {
        var stateComp = args.Component;

        if (stateComp.CurrentState == MobState.Dead)
        {
            ent.Comp.HasDied = true;
            EndWaltz(ent); // its over bros
            DoVoidAnnounce(ent, "end");
        }

        // in the rare case that they are revived for whatever reason
        if (stateComp.CurrentState == MobState.Alive && ent.Comp.HasDied)
        {
            ent.Comp.HasDied = false;
            BeginWaltz(ent); // we're back bros
            DoVoidAnnounce(ent, "restart");
        }
    }


    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnShutdown(Entity<AristocratComponent> ent, ref ComponentShutdown args)
    {
        EndWaltz(ent); // its over bros
        DoVoidAnnounce(ent, "end");

// Reserve start: Trauma heretic

        if (TerminatingOrDeleted(ent))
            return;

        _movement.RefreshWeightlessModifiers(ent.Owner);
        _gravity.RefreshWeightless(ent.Owner, false);

// Reserve end
    }

    private List<EntityCoordinates> GetTiles(EntityCoordinates coords, int range)
    {
        var tiles = new List<EntityCoordinates>();

        for (var y = -range; y <= range; y++)
        {
            for (var x = -range; x <= range; x++)
            {
                var offset = new Vector2(x, y);

                var pos = coords.Offset(offset).SnapToGrid(EntityManager);
                tiles.Add(pos);
            }
        }

        return tiles;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime; // Reserve: Trauma heretic
        var query = EntityQueryEnumerator<AristocratComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var aristocrat, out var xform))
        {
/* Reserve: removed
            aristocrat.UpdateTimer += frameTime;

            if (aristocrat.UpdateTimer < aristocrat.UpdateDelay)
*/
            if (aristocrat.NextUpdate > now) // Reserve: Trauma heretic
                continue;

            aristocrat.NextUpdate = now + aristocrat.UpdateDelay; // Reserve: Trauma heretic
            Cycle((uid, aristocrat, xform));
/* Reserve: removed
            aristocrat.UpdateTimer = 0;
*/
        }

/* Reserve: removed
        _accumulator += frameTime;

        if (_accumulator < ConduitDelay)
*/
        if (_nextUpdate > now) // Reserve: Trauma heretic
            return;

/* Reserve: removed
        _accumulator = 0f;

        var airlockQuery = GetEntityQuery<AirlockComponent>();
        var xformQuery = GetEntityQuery<TransformComponent>();
        var hereticQuery = GetEntityQuery<HereticComponent>();
        var ghoulQuery = GetEntityQuery<GhoulComponent>();
        var statusQuery = GetEntityQuery<StatusEffectsComponent>();
*/
        _nextUpdate = now + ConduitDelay; // Reserve: Trauma heretic

        HashSet<EntityUid> ignored = new();
        var conduitQuery = EntityQueryEnumerator<VoidConduitComponent, TransformComponent>();
        while (conduitQuery.MoveNext(out var uid, out var conduit, out var xform))
        {
            if (!conduit.Active) // Skip first iteration
            {
                conduit.Active = true;
                continue;
            }

            FreezeAtmos((uid, xform));

/* Reserve: removed
            var (pos, rot) = _xform.GetWorldPositionRotation(xform, xformQuery);
*/
            var (pos, rot) = _xform.GetWorldPositionRotation(xform); // Reserve: Trauma heretic

            var box = Box2.CenteredAround(pos, Vector2.One * (1f + conduit.Range * 2f));
            var rotated = new Box2Rotated(box, rot, pos);

            List<EntityUid> affected = new();
/* Reserve: removed
            var result = _lookup.GetEntitiesIntersecting(xform.MapID, rotated);
            foreach (var ent in result)
*/
            // Reserve start: Trauma heretic
            _targets.Clear();
            _lookup.GetEntitiesIntersecting(xform.MapID, rotated, _targets);
            foreach (var ent in _targets)
            // Reserve end
            {
                if (ignored.Contains(ent))
                    continue;

                if (_heretic.IsHereticOrGhoul(ent))
                {
                    ignored.Add(ent);
/* Reserve: removed
                    if (statusQuery.TryComp(ent, out var status))
                    {
                        _status.TryAddStatusEffect<PressureImmunityComponent>(ent,
                            "PressureImmunity",
                            TimeSpan.FromSeconds(2),
                            true,
                            status);
                    }
*/
                    _status.TryUpdateStatusEffectDuration(ent.Owner, PressureImmunity, TimeSpan.FromSeconds(2)); // Reserve: Trauma heretic
                    continue;
                }

                if (_voidcurse.DoCurse(ent))
                {
                    ignored.Add(ent);
                    affected.Add(ent);
                    continue;
                }

                var dmg = conduit.StructureDamage;

/* Reserve: removed
                var windowTag = "Window";  // Reserve edit: Fix warnings
                if (airlockQuery.HasComp(ent))
*/
                if (_airlockQuery.HasComp(ent) || _tag.HasTag(ent, AirlockAssembly)) // Reserve: Trauma heretic
                {
                    _audio.PlayPvs(conduit.AirlockDamageSound, Transform(ent).Coordinates);
                    ignored.Add(ent);
                    affected.Add(ent);
/* Reserve: removed
                    _damage.TryChangeDamage(ent,
*/
                    _damage.ChangeDamage(ent.AsNullable(), // Reserve: Trauma heretic
                        dmg * _rand.NextFloat(conduit.MinMaxAirlockDamageMultiplier.X,
                            conduit.MinMaxAirlockDamageMultiplier.Y),
                        origin: uid); // Reserve: conduit origin
                }
/* Reserve: removed
                else if (_tag.HasTag(ent, windowTag))  // Reserve edit: Fix warnings
*/
                else if (_tag.HasTag(ent, Window)) // Reserve: Trauma heretic
                {
                    _audio.PlayPvs(conduit.WindowDamageSound, Transform(ent).Coordinates);
                    ignored.Add(ent);
                    affected.Add(ent);
/* Reserve: removed
                    _damage.TryChangeDamage(ent,
*/
                    _damage.ChangeDamage(ent.AsNullable(), // Reserve: Trauma heretic
                        dmg * _rand.NextFloat(conduit.MinMaxWindowDamageMultiplier.X,
                            conduit.MinMaxWindowDamageMultiplier.Y),
                        origin: uid); // Reserve: conduit origin
                }
            }

            if (affected.Count > 0)
                _color.RaiseEffect(Color.Black, affected, Filter.Pvs(uid, 3f, EntityManager));

            if (conduit.Range < conduit.MaxRange)
            {
                conduit.Range++;
                Dirty(uid, conduit);
            }
        }
    }

    private void Cycle(Entity<AristocratComponent, TransformComponent> ent)
    {
/* Reserve: removed
        if (TryComp(ent, out PhysicsComponent? physics))
            _physics.SetBodyStatus(ent.Owner, physics, BodyStatus.InAir);

*/
        if (ent.Comp1.HasDied) // powers will only take effect for as long as we're alive
            return;

        var step = ent.Comp1.UpdateStep;

        if (step % 100 == 0)
        {
            step = 10;
        }

        if (step % 10 == 0)
            FreezeNoobs(ent);

        switch (step % 4)
        {
            case 0:
                ExtinguishFires(ent);
                break;
            case 1:
                FreezeAtmos((ent.Owner, ent.Comp2));
                break;
            case 2:
                DoChristmas(ent);
                break;
            case 3:
                SpookyLights(ent);
                break;
        }

        ent.Comp1.UpdateStep++;
/* Reserve: removed
    }

    private void FreezeBullet(Entity<AristocratComponent, TransformComponent?, PhysicsComponent?> ent,
        Entity<ProjectileComponent, AffectedByVoidAuraComponent, PhysicsComponent> bullet)
    {
        if (!Resolve(ent, ref ent.Comp2, ref ent.Comp3, false))
            return;

        var (uid, proj, affected, physics) = bullet;

        if (proj.Shooter == ent)
            return;

        var (pos, rot) = _xform.GetWorldPositionRotation(uid);

        var dir = pos - _xform.GetWorldPosition(ent.Comp2);
        var targetVelocity = dir.Length();

        if (targetVelocity > ent.Comp1.Range)
            return;

        // antihoming
        var homing = EnsureComp<HomingProjectileComponent>(uid);
        homing.Target = ent;
        var multiplier = MathHelper.Lerp(10f, 0f, Math.Clamp(targetVelocity * 2f / ent.Comp1.Range, 0f, 1f));
        homing.HomingSpeed = -128f * multiplier;
        Dirty(uid, homing);

        affected.OldVelocity ??= physics.LinearVelocity.Length();
        var oldLength = affected.OldVelocity.Value;

        var curVelocity = physics.LinearVelocity.Length();

        if (curVelocity < 0.01f)
            return;

        var dot = Vector2.Dot(dir, rot.ToWorldVec()) +
                  Vector2.Dot(dir, rot.ToVec()) +
                  Vector2.Dot(dir, rot.Opposite().ToVec());
        var modifier = MathF.Max(0f, dot);

        // If heretic is lying down, walking or moving slowly, bullets are slowed down even more
        var waltzMultiplier = TryComp(ent, out InputMoverComponent? mover) && !mover.Sprinting ||
            _standing.IsDown(ent.Owner) || ent.Comp3.LinearVelocity.Length() <= 2.5f
            ? 1f
            : 2f;

        targetVelocity = MathF.Max(5f, targetVelocity * (2f * waltzMultiplier + modifier * oldLength));
        targetVelocity = MathF.Min(targetVelocity, oldLength);

        if (MathF.Abs(curVelocity - targetVelocity) < 0.01f)
            return;

        _physics.SetLinearVelocity(uid, physics.LinearVelocity / curVelocity * targetVelocity, body: physics);
*/
    }

    // makes shit cold
    private void FreezeAtmos(Entity<TransformComponent> ent)
    {
        var mix = _atmos.GetTileMixture((ent, Transform(ent)));
        var freezingTemp = Atmospherics.T0C;

        if (mix != null)
        {
            if (mix.Temperature > freezingTemp)
                mix.Temperature = freezingTemp;

            mix.Temperature -= 100f;
        }
    }

    // extinguish gases on tiles
    private void ExtinguishFiresTiles(Entity<AristocratComponent, TransformComponent> ent)
    {
        var coords = ent.Comp2.Coordinates;
        var tiles = GetTiles(coords, (int) ent.Comp1.Range);

        if (tiles.Count == 0)
            return;

        foreach (var pos in tiles)
        {
            var tile = _turf.GetTileRef(pos);

            if (tile == null)
                continue;

            _atmos.HotspotExtinguish(tile.Value.GridUid, tile.Value.GridIndices);
        }
    }

    // extinguish ppl and stuff
    private void ExtinguishFires(Entity<AristocratComponent, TransformComponent> ent)
    {
        var coords = ent.Comp2.Coordinates;
/* Reserve: removed
        var fires = _lookup.GetEntitiesInRange<FlammableComponent>(coords, ent.Comp1.Range);
*/
        // Reserve start: Trauma heretic
        _fires.Clear();
        _lookup.GetEntitiesInRange(coords, ent.Comp1.Range, _fires);
        // Reserve end

/* Reserve: removed
        foreach (var (uid, flam) in fires)
*/
        foreach (var target in _fires) // Reserve: Trauma heretic
        {
/* Reserve: removed
            if (flam.OnFire)
                _flammable.Extinguish(uid, flam);
*/
            if (TryComp<FlammableComponent>(target.Owner, out var flam)) // Reserve: Trauma heretic
                _flammable.Extinguish(target.Owner, flam); // Reserve: Trauma heretic
        }

        ExtinguishFiresTiles(ent);
    }

    // replaces certain things with their winter analogue (amongst other things)
    private void DoChristmas(Entity<AristocratComponent, TransformComponent> ent)
    {
        SpawnTiles(ent);

        var coords = ent.Comp2.Coordinates;

/* Reserve: removed
        var tags = _lookup.GetEntitiesInRange<TagComponent>(coords, ent.Comp1.Range, LookupFlags.Static);
*/
        // Reserve start: Trauma heretic
        _walls.Clear();
        _lookup.GetEntitiesInRange(coords, ent.Comp1.Range, _walls, LookupFlags.Static);
        // Reserve end

/* Reserve: removed
        foreach (var (uid, tag) in tags)
*/
        foreach (var uid in _walls) // Reserve: Trauma heretic
        {
/* Reserve: removed
            // walls
            var wallTag = "Wall";  // Reserve edit: Fix warnings
            if (!_tag.HasTag(tag, wallTag) || !_rand.Prob(.45f) ||  // Reserve edit: Fix warnings
                (Prototype(uid)?.ID ?? string.Empty) == IceWallPrototype)
*/
            if (!_rand.Prob(.45f)) // Reserve: Trauma heretic
                continue;

            Spawn(IceWallPrototype, Transform(uid).Coordinates);
            QueueDel(uid);
        }
    }

    // kill the lights
    private void SpookyLights(Entity<AristocratComponent, TransformComponent> ent)
    {
        var coords = ent.Comp2.Coordinates;
        var lights = _lookup.GetEntitiesInRange<PoweredLightComponent>(coords, ent.Comp1.Range, LookupFlags.Static);

        foreach (var (uid, light) in lights)
        {
            _light.TryDestroyBulb(uid, light);
        }
    }

    // curses noobs
    private void FreezeNoobs(Entity<AristocratComponent, TransformComponent> ent)
    {
        var coords = ent.Comp2.Coordinates;
        var noobs = _lookup.GetEntitiesInRange<MobStateComponent>(coords, ent.Comp1.Range);

        foreach (var noob in noobs)
        {
/* Reserve: removed
            // Apply up to 3 void chill stacks
            _voidcurse.DoCurse(noob, 1, 3);
*/
            // Reserve start: Trauma heretic
            // Apply up to 4 void chill stacks
            _voidcurse.DoCurse(noob, 1, 4);
            // Reserve end
        }
    }

    private void SpawnTiles(Entity<AristocratComponent, TransformComponent> ent)
    {
/* Reserve: removed
        if (!TryComp<MapGridComponent>(ent.Comp2.GridUid, out var grid))
*/
        if (!Exists(ent.Comp2.GridUid)) // Reserve: Trauma heretic
            return;

        var tiles = GetTiles(ent.Comp2.Coordinates, (int) ent.Comp1.Range);

        if (tiles.Count == 0)
            return;

        // it's christmas!!
        foreach (var pos in tiles)
        {
            if (!_rand.Prob(.3f))
                continue;

            var tile = _turf.GetTileRef(pos);

            if (tile == null)
                continue;

/* Reserve: removed
            var newTile = _prot.Index(SnowTilePrototype);
*/
            var newTile = ProtoMan.Index(SnowTilePrototype); // Reserve: Trauma heretic
            _tile.ReplaceTile(tile.Value, newTile);

            // TODO: turf or something bruh // Reserve: Trauma heretic
            var condition = _lookup.GetEntitiesInRange(pos, .1f, LookupFlags.Static | LookupFlags.Sensors)
                .All(e => Prototype(e)?.ID != IceTilePrototype.Id);
            if (condition)
                Spawn(IceTilePrototype, pos);
        }
    }
}
