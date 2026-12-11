using System.Numerics;
using Content.Goobstation.Maths.FixedPoint;
using Content.Server.Actions;
using Content.Server.Ghost;
using Content.Shared._Reserve.Antags.Vampires;
using Content.Shared._Reserve.Antags.Vampires.Components;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Atmos.Components;
using Content.Shared.Body.Components;
using Content.Shared.Buckle;
using Content.Shared.Buckle.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Light.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Rejuvenate;
using Content.Shared.Storage.Components;
using Content.Shared.Storage.EntitySystems;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Reserve.Antags.Vampires.Systems;

public sealed class VampireLairSystem : EntitySystem
{
    private static readonly ProtoId<DamageGroupPrototype> BruteGroupId = "Brute";
    private static readonly ProtoId<DamageGroupPrototype> BurnGroupId = "Burn";
    private static readonly ProtoId<DamageGroupPrototype> GeneticGroupId = "Genetic";
    private static readonly ProtoId<DamageTypePrototype> PoisonTypeId = "Poison";
    private static readonly ProtoId<DamageTypePrototype> OxyLossTypeId = "Asphyxiation";
    private static readonly ProtoId<DamageTypePrototype> HeatTypeId = "Heat";

    [Dependency] private readonly ActionsSystem _actions = default!;
    [Dependency] private readonly SharedAppearanceSystem _appearance = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedBuckleSystem _buckle = default!;
    [Dependency] private readonly SharedContainerSystem _container = default!;
    [Dependency] private readonly DamageableSystem _damageable = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfter = default!;
    [Dependency] private readonly SharedEntityStorageSystem _entityStorage = default!;
    [Dependency] private readonly GhostSystem _ghost = default!;
    [Dependency] private readonly EntityLookupSystem _lookup = default!;
    [Dependency] private readonly MetaDataSystem _meta = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly SharedSolutionContainerSystem _solution = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly VampireSystem _vampire = default!;

    private readonly Dictionary<EntityUid, EntityUid> _pendingRunes = new();
    private TimeSpan _nextCoffinUpdate = TimeSpan.Zero;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<VampireComponent, VampireCreateLairActionEvent>(OnCreateLair);
        SubscribeLocalEvent<VampireComponent, VampireLairDoAfterEvent>(OnLairDoAfter);
        SubscribeLocalEvent<VampireComponent, VampireTeleportLairActionEvent>(OnTeleportLair);

        SubscribeLocalEvent<VampireLairComponent, BeforeDamageChangedEvent>(OnLairBeforeDamage);
        SubscribeLocalEvent<VampireLairComponent, ComponentShutdown>(OnLairShutdown);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        if (now < _nextCoffinUpdate)
            return;

        _nextCoffinUpdate = now + TimeSpan.FromSeconds(1);

        if (_pendingRunes.Count > 0)
        {
            List<EntityUid>? stale = null;
            foreach (var (vampUid, rune) in _pendingRunes)
            {
                if (Exists(vampUid) && HasComp<VampireComponent>(vampUid))
                    continue;

                if (Exists(rune))
                    QueueDel(rune);
                stale ??= new();
                stale.Add(vampUid);
            }

            if (stale != null)
            {
                foreach (var vampUid in stale)
                    _pendingRunes.Remove(vampUid);
            }
        }

        var query = EntityQueryEnumerator<VampireComponent>();
        while (query.MoveNext(out var uid, out var vamp))
        {
            if (!_container.TryGetContainingContainer((uid, null, null), out var container))
                continue;

            var parent = container.Owner;
            if (!IsCoffin(parent, out _))
                continue;

            if (vamp.Nullification > 0)
                _vampire.AdjustNullification(uid, vamp, -1);

            if (TryComp<VampireLairComponent>(parent, out var lair) && lair.Vampire == uid)
            {
                var heal = new DamageSpecifier();
                heal += new DamageSpecifier(_proto.Index(BruteGroupId), -FixedPoint2.New(5));
                heal += new DamageSpecifier(_proto.Index(BurnGroupId), -FixedPoint2.New(5));
                heal += new DamageSpecifier(_proto.Index(GeneticGroupId), -FixedPoint2.New(5));
                heal += new DamageSpecifier(_proto.Index(PoisonTypeId), -FixedPoint2.New(5));
                heal += new DamageSpecifier(_proto.Index(OxyLossTypeId), -FixedPoint2.New(5));
                _damageable.TryChangeDamage(uid, heal, true, targetPart: TargetBodyPart.All);
            }
        }
    }

    private bool IsCoffin(EntityUid uid, out EntityStorageComponent? storage)
    {
        storage = null;
        if (!TryComp(uid, out storage))
            return false;

        return MetaData(uid).EntityPrototype?.ID == "CrateCoffin";
    }

    private void OnCreateLair(EntityUid uid, VampireComponent vamp, ref VampireCreateLairActionEvent args)
    {
        if (args.Handled)
            return;

        var target = args.Target;
        if (!IsCoffin(target, out _))
        {
            _popup.PopupEntity(Loc.GetString("vampire-lair-only-coffin"), uid, uid, PopupType.Medium);
            return;
        }

        if (HasComp<VampireLairComponent>(target))
        {
            _popup.PopupEntity(Loc.GetString("vampire-lair-already-claimed"), uid, uid, PopupType.MediumCaution);
            return;
        }

        if (vamp.Lair != null && Exists(vamp.Lair))
        {
            _popup.PopupEntity(Loc.GetString("vampire-lair-already-have"), uid, uid, PopupType.MediumCaution);
            return;
        }

        if (_pendingRunes.TryGetValue(uid, out var oldRune) && Exists(oldRune))
            QueueDel(oldRune);

        var rune = SpawnAttachedTo(args.RunePrototype, new EntityCoordinates(target, Vector2.Zero));
        _pendingRunes[uid] = rune;

        if (TryComp<BloodstreamComponent>(uid, out var bloodstream)
            && _solution.TryGetSolution(uid, bloodstream.BloodSolutionName, out _, out var bloodSol)
            && bloodSol.Volume > FixedPoint2.Zero)
        {
            _appearance.SetData(rune, VampiricRuneVisuals.Color, bloodSol.GetColor(_proto));
        }

        foreach (var light in _lookup.GetEntitiesInRange<PoweredLightComponent>(Transform(uid).Coordinates, 5f))
            _ghost.DoGhostBooEvent(light.Owner);

        _audio.PlayPvs(args.BeforeCreationSound, target);
        _popup.PopupEntity(Loc.GetString("vampire-lair-creating"), uid, uid, PopupType.Medium);

        var doAfter = new DoAfterArgs(EntityManager, uid, args.Duration, new VampireLairDoAfterEvent(), uid, target: target)
        {
            BreakOnDamage = true,
            BreakOnMove = true,
            BlockDuplicate = true
        };

        if (_doAfter.TryStartDoAfter(doAfter))
        {
            args.Handled = true;
        }
        else
        {
            if (Exists(rune))
                QueueDel(rune);
            _pendingRunes.Remove(uid);
        }
    }

    private void OnLairDoAfter(EntityUid uid, VampireComponent vamp, ref VampireLairDoAfterEvent args)
    {
        if (args.Handled)
            return;

        _pendingRunes.Remove(uid, out var pendingRune);

        if (args.Cancelled || args.Target is not { } target || !IsCoffin(target, out _))
        {
            if (pendingRune.Valid && Exists(pendingRune))
                QueueDel(pendingRune);
            return;
        }

        if (HasComp<VampireLairComponent>(target))
        {
            if (pendingRune.Valid && Exists(pendingRune))
                QueueDel(pendingRune);
            _popup.PopupEntity(Loc.GetString("vampire-lair-already-claimed"), uid, uid, PopupType.MediumCaution);
            return;
        }

        var lair = EnsureComp<VampireLairComponent>(target);
        lair.Vampire = uid;
        lair.Rune = pendingRune;
        Dirty(target, lair);

        var flammable = EnsureComp<FlammableComponent>(target);
        flammable.AlwaysCombustible = true;
        flammable.Damage = new DamageSpecifier(_proto.Index(HeatTypeId), FixedPoint2.New(10));

        _damageable.SetDamageModifierSetId(target, "VampireCoffin");
        _meta.SetEntityDescription(target, Loc.GetString("vampire-lair-coffin-desc"));

        vamp.Lair = target;
        Dirty(uid, vamp);

        if (vamp.ActionEntities.TryGetValue(vamp.CreateLairActionId, out var createAction))
        {
            _actions.RemoveAction(uid, createAction);
            vamp.ActionEntities.Remove(vamp.CreateLairActionId);
        }

        if (!vamp.ActionEntities.ContainsKey(vamp.TeleportLairActionId))
        {
            EntityUid? tpAction = null;
            _actions.AddAction(uid, ref tpAction, vamp.TeleportLairActionId, uid);
            if (tpAction != null)
                vamp.ActionEntities[vamp.TeleportLairActionId] = tpAction.Value;
        }

        if (Exists(target))
        {
            var sound = new Robust.Shared.Audio.SoundPathSpecifier("/Audio/_Reserve/Effects/vampire/sound_hallucinations_im_here1.ogg");
            _audio.PlayPvs(sound, target);
        }

        _popup.PopupEntity(Loc.GetString("vampire-lair-created"), uid, uid, PopupType.Large);
        args.Handled = true;
    }

    private void OnTeleportLair(EntityUid uid, VampireComponent vamp, ref VampireTeleportLairActionEvent args)
    {
        if (args.Handled)
            return;

        if (vamp.Lair is not { } lair || TerminatingOrDeleted(lair) || !TryComp<EntityStorageComponent>(lair, out var storage))
        {
            _popup.PopupEntity(Loc.GetString("vampire-lair-missing"), uid, uid, PopupType.MediumCaution);
            return;
        }

        if (_mobState.IsAlive(uid))
        {
            _popup.PopupEntity(Loc.GetString("vampire-lair-must-be-incapacitated"), uid, uid, PopupType.MediumCaution);
            return;
        }

        if (TryComp<BuckleComponent>(uid, out var buckle) && buckle.Buckled)
            _buckle.TryUnbuckle((uid, buckle), uid, popup: false);

        if (TryComp<BuckleComponent>(uid, out var buckleAfter) && buckleAfter.Buckled)
            return;

        var alreadyInLair = _container.TryGetContainingContainer((uid, null, null), out var existingContainer) &&
                            existingContainer.Owner == lair;

        if (!alreadyInLair)
        {
            if (_container.IsEntityInContainer(uid))
                return;

            if (storage.Open && !_entityStorage.TryCloseStorage(lair))
            {
                _popup.PopupEntity(Loc.GetString("vampire-lair-missing"), uid, uid, PopupType.MediumCaution);
                return;
            }

            if (!_entityStorage.CanInsert(uid, lair, storage) || !_entityStorage.Insert(uid, lair, storage))
            {
                _popup.PopupEntity(Loc.GetString("vampire-lair-missing"), uid, uid, PopupType.MediumCaution);
                return;
            }
        }

        RaiseLocalEvent(uid, new RejuvenateEvent(uncuff: false, resetActions: false));
        _popup.PopupEntity(Loc.GetString("vampire-lair-teleported"), uid, uid, PopupType.Large);
        args.Handled = true;
    }

    private void OnLairBeforeDamage(Entity<VampireLairComponent> ent, ref BeforeDamageChangedEvent args)
    {
        FixedPoint2 heatDamage = FixedPoint2.Zero;
        if (args.Damage.DamageDict.TryGetValue(HeatTypeId, out var rawHeat) && rawHeat > FixedPoint2.Zero)
            heatDamage = rawHeat;

        args.Damage.DamageDict.Clear();
        if (heatDamage > FixedPoint2.Zero)
        {
            args.Damage.DamageDict[HeatTypeId] = heatDamage;

            if (ent.Comp.Vampire is { } vamp && Exists(vamp))
            {
                var now = _timing.CurTime;
                if (now >= ent.Comp.NextPopup)
                {
                    ent.Comp.NextPopup = now + ent.Comp.PopupCooldown;
                    Dirty(ent);
                    _popup.PopupEntity(Loc.GetString("vampire-lair-under-attack"), vamp, vamp, PopupType.LargeCaution);
                }
            }
        }
        else
        {
            args.Cancelled = true;
        }
    }

    private void OnLairShutdown(Entity<VampireLairComponent> ent, ref ComponentShutdown args)
    {
        if (ent.Comp.Rune is { } rune && Exists(rune))
            QueueDel(rune);

        if (ent.Comp.Vampire is { } vamp && TryComp<VampireComponent>(vamp, out var vampComp) && vampComp.Lair == ent.Owner)
        {
            vampComp.Lair = null;

            if (!TerminatingOrDeleted(vamp))
            {
                if (vampComp.ActionEntities.Remove(vampComp.TeleportLairActionId, out var tpAction))
                    _actions.RemoveAction(vamp, tpAction);

                if (!vampComp.ActionEntities.ContainsKey(vampComp.CreateLairActionId))
                {
                    EntityUid? createAction = null;
                    _actions.AddAction(vamp, ref createAction, vampComp.CreateLairActionId, vamp);
                    if (createAction != null)
                        vampComp.ActionEntities[vampComp.CreateLairActionId] = createAction.Value;
                }

                _popup.PopupEntity(Loc.GetString("vampire-lair-destroyed"), vamp, vamp, PopupType.LargeCaution);
            }

            Dirty(vamp, vampComp);
        }
    }
}
