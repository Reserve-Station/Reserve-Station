// SPDX-License-Identifier: AGPL-3.0-or-later


using Content.Shared.Heretic.Components;
using Content.Shared.Heretic.Prototypes;
using System.Linq;
using System.Numerics;
using Content.Goobstation.Common.BlockTeleport;
using Content.Goobstation.Common.Weapons;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Goobstation.Wizard.SanguineStrike;
using Content.Shared._Reserve.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Blade;
using Content.Shared._Reserve.Heretic.Components.StatusEffects;
using Content.Shared._Reserve.Heretic.Events;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Shitcode.Heretic.Systems.Abilities;
using Content.Shared.Actions.Components;
using Content.Shared.Charges.Components;
using Content.Shared.Charges.Systems;
using Content.Shared.CombatMode;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.EntityEffects;
using Content.Shared.Examine;
using Content.Shared.Heretic;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Physics;
using Content.Shared.Popups;
using Content.Shared.StatusEffectNew;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Shared._Shitcode.Heretic.Systems;

public sealed class SharedHereticBladeSystem : EntitySystem // Reserve: Trauma heretic blade
{
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedTransformSystem _xform = default!;
    [Dependency] private readonly SharedHereticCombatMarkSystem _combatMark = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly SharedSanguineStrikeSystem _sanguine = default!;
    [Dependency] private readonly CosmosComboSystem _combo = default!;
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;
    [Dependency] private readonly SharedMeleeWeaponSystem _melee = default!;
    [Dependency] private readonly SharedCombatModeSystem _combat = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly SharedHereticSystem _heretic = default!;
    // Reserve start: Trauma heretic dependencies
    [Dependency] private readonly SharedHereticAbilitySystem _ability = default!;
    [Dependency] private readonly SharedEntityEffectsSystem _effects = default!;
    [Dependency] private readonly StatusEffectsSystem _status = default!;
    [Dependency] private readonly SharedChargesSystem _charges = default!;
    // Reserve end

    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly INetManager _net = default!;

    // Reserve start: Trauma blade break queries and handlers
    private EntityQuery<HereticActionBladeBreakRechargeComponent> _bladeBreakRechargeQuery;
    private EntityQuery<LimitedChargesComponent> _limitedQuery;

    public override void Initialize()
    {
        base.Initialize();

        _bladeBreakRechargeQuery = GetEntityQuery<HereticActionBladeBreakRechargeComponent>();
        _limitedQuery = GetEntityQuery<LimitedChargesComponent>();

        SubscribeLocalEvent<HereticBladeComponent, UseInHandEvent>(OnInteract);
        SubscribeLocalEvent<HereticBladeComponent, ExaminedEvent>(OnExamine);
        SubscribeLocalEvent<HereticBladeComponent, MeleeHitEvent>(OnMeleeHit);
        SubscribeLocalEvent<HereticBladeComponent, GetLightAttackRangeEvent>(OnGetRange);
        SubscribeLocalEvent<HereticBladeComponent, LightAttackSpecialInteractionEvent>(OnSpecial);
        SubscribeLocalEvent<HereticBladeComponent, AfterInteractEvent>(OnAfterInteract);
        SubscribeLocalEvent<HereticBladeComponent, BeforeDamageOtherOnHitEvent>(OnBeforeThrowDamage);
        SubscribeLocalEvent<HereticBladeComponent, ThrowDoHitEvent>(OnThrowHit);
        SubscribeLocalEvent<HereticBladeComponent, BladeBladeBonusEvent>(OnBladeBlade);
        SubscribeLocalEvent<HereticBladeComponent, CosmosBladeBonusEvent>(OnCosmosBlade);
        SubscribeLocalEvent<HereticBladeComponent, HereticBladeBonusWoundingEvent>(OnWoundingBonus);
        SubscribeLocalEvent<HereticBladeComponent, HereticBladeBonusDamageEvent>(OnDamageBonus);
        SubscribeLocalEvent<ActionsContainerComponent, HereticBladeBreakFailOverrideEvent>(OnInteract);
    }

    private void OnBladeBlade(Entity<HereticBladeComponent> ent, ref BladeBladeBonusEvent args)
    {
        args.BonusDamage += args.ExtraDamage;

        var user = args.User;

        if (!TryComp(user, out SilverMaelstromComponent? maelstrom))
            return;

        var aliveMobsCount = args.HitEntities.Count(x => x != user && _mobState.IsAlive(x));

        args.BonusDamage += args.ExtraDamage * maelstrom.ExtraDamageMultiplier;
        if (aliveMobsCount <= 0 || !TryComp<DamageableComponent>(user, out var dmg))
            return;

        var heal = args.BaseDamage.GetTotal() * aliveMobsCount * maelstrom.LifestealHealMultiplier;

        _sanguine.LifeSteal(user, heal, dmg);
    }

    private void OnCosmosBlade(Entity<HereticBladeComponent> ent, ref CosmosBladeBonusEvent args)
    {
        args.BonusDamage += args.ExtraDamage;

        var hitEnts = args.HitEntities;

        if (hitEnts.Count == 0)
            return;

        _combo.ComboProgress(args.User, args.PathStage, hitEnts);
    }

    private void OnWoundingBonus(Entity<HereticBladeComponent> ent, ref HereticBladeBonusWoundingEvent args)
    {
        var stage = args.PathStage;
        var defaultPair = new KeyValuePair<int, float>(0, 1f);
        var woundingMultiplier = args.WoundingBonus.LastOrDefault(x => x.Key <= stage, defaultPair).Value;
        if (woundingMultiplier <= 1f)
            return;
        foreach (var dmgType in args.BaseDamage.DamageDict.Keys)
        {
            if (!args.BaseDamage.WoundSeverityMultipliers.TryGetValue(dmgType, out var mult))
                args.BaseDamage.WoundSeverityMultipliers[dmgType] = woundingMultiplier;
            else
                args.BaseDamage.WoundSeverityMultipliers[dmgType] = mult * woundingMultiplier;
        }
    }

    private void OnDamageBonus(Entity<HereticBladeComponent> ent, ref HereticBladeBonusDamageEvent args)
    {
        args.BonusDamage += args.ExtraDamage;
    }

    private void OnGetRange(Entity<HereticBladeComponent> ent, ref GetLightAttackRangeEvent args)
    {
        if (args.Target == null)
            return;

        var user = args.User;

        if (!_heretic.TryGetHereticComponent(user, out var heretic, out _))
            return;

        if (ent.Comp.Path != heretic.CurrentPath)
            return;

        // Required for seeking blade, client weapon code should send attack event regardless of distance
        if (heretic.CurrentPath == HereticPath.Void && heretic.PathStage >= 7)
        {
            if (_net.IsServer)
                return;

            args.Range = 16f;
            args.Cancel = true;
            return;
        }

        if (heretic.CurrentPath != HereticPath.Cosmos)
            return;

        if (HasComp<StarMarkComponent>(args.Target.Value) && heretic.PathStage >= 7)
        {
            if (heretic.Ascended)
            {
                args.Range = Math.Max(args.Range, 3.5f);
                return;
            }

            args.Range = Math.Max(args.Range, 2.5f);
        }

        if (_status.TryEffectsWithComp<StarTouchedStatusEffectComponent>(args.Target.Value, out var effects) &&
            effects.Any(x => x.Comp1.User == user))
            args.Range = Math.Max(args.Range, 3.5f);
    }

    // Void seeking blade

    private void OnSpecial(Entity<HereticBladeComponent> ent, ref LightAttackSpecialInteractionEvent args)
    {
        if (args.Target == null)
            return;

        if (SeekingBladeTeleport(ent, args.User, args.Target.Value, args.Range))
            args.Cancel = true;
    }

    private void OnAfterInteract(Entity<HereticBladeComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Target == null)
            return;

        if (SeekingBladeTeleport(ent, args.User, args.Target.Value))
            args.Handled = true;
    }

    private bool SeekingBladeTeleport(Entity<HereticBladeComponent> ent,
        EntityUid user,
        EntityUid target,
        float minRange = 0f,
        float maxRange = 16f)
    {
        var ev = new TeleportAttemptEvent();
        RaiseLocalEvent(user, ref ev);
        if (ev.Cancelled)
            return false;

        if (target == user || ent.Comp.Path != HereticPath.Void ||
            !_heretic.TryGetHereticComponent(user, out var heretic, out _) ||
            !TryComp(user, out CombatModeComponent? combat) ||
            heretic is not { CurrentPath: HereticPath.Void, PathStage: >= 7 } || !HasComp<MobStateComponent>(target) ||
            !TryComp(ent, out MeleeWeaponComponent? melee) || melee.NextAttack > _timing.CurTime)
            return false;

        var xform = Transform(user);
        var targetXform = Transform(target);

        if (xform.MapID != targetXform.MapID)
            return false;

        var coords = _xform.GetWorldPosition(xform);
        var targetCoords = _xform.GetWorldPosition(targetXform);

        var dir = targetCoords - coords;
        var len = dir.Length();
        if (len >= maxRange || len <= minRange)
            return false;

        var normalized = new Vector2(dir.X / len, dir.Y / len);
        var ray = new CollisionRay(coords,
            normalized,
            (int) (CollisionGroup.Impassable | CollisionGroup.InteractImpassable));
        var result = _physics.IntersectRay(xform.MapID, ray, len, user).FirstOrNull();
        if (result != null && result.Value.HitEntity != target)
            return false;

        var newPos = result?.HitPos ?? targetCoords - normalized * 0.5f;

        _audio.PlayPredicted(ent.Comp.DepartureSound, xform.Coordinates, user);
        _xform.SetWorldPosition(user, newPos);
        var combatMode = _combat.IsInCombatMode(user, combat);
        _combat.SetInCombatMode(user, true, combat);
        if (!_melee.AttemptLightAttack(user, ent.Owner, melee, target))
            melee.NextAttack = _timing.CurTime + TimeSpan.FromSeconds(1f / _melee.GetAttackRate(ent, user, melee));
        melee.NextAttack += TimeSpan.FromSeconds(0.5);
        Dirty(ent.Owner, melee);
        _combat.SetInCombatMode(user, combatMode, combat);
        _audio.PlayPredicted(ent.Comp.ArrivalSound, xform.Coordinates, user);
        return true;
    }

    public void ApplySpecialEffect(EntityUid performer, EntityUid target, Entity<HereticBladeComponent> blade)
    {
        if (!_heretic.TryGetHereticComponent(performer, out var hereticComp, out _))
            return;

        var stage = hereticComp.PathStage;

        var defaultPair = new KeyValuePair<int, float>(0, 1f);
        var prob = blade.Comp.Probabilities.LastOrDefault(x => x.Key <= stage, defaultPair).Value;
        if (prob <= 0f)
            return;

        if (blade.Comp.Effects is not { } effects)
            return;

        foreach (var effect in effects)
        {
            _effects.TryApplyEffect(target, effect, effect.ScaleProbability ? prob : 1f, performer);
        }
    }

    private void OnInteract(Entity<ActionsContainerComponent> ent, ref HereticBladeBreakFailOverrideEvent args)
    {
        foreach (var action in ent.Comp.Container.ContainedEntities)
        {
            if (!_limitedQuery.TryComp(action, out var limited) || limited.LastCharges >= limited.MaxCharges)
                continue;

            if (!_bladeBreakRechargeQuery.TryComp(action, out var rechargeComp))
                continue;

            _charges.AddCharges((action, limited), rechargeComp.ChargeGain);
            _popup.PopupEntity(Loc.GetString("heretic-blade-break-spell-recharge-message", ("spell", action)),
                args.User,
                args.User);
            args.ShouldShatter = true;
            return;
        }
    }

    private void OnInteract(Entity<HereticBladeComponent> ent, ref UseInHandEvent args)
    {
        if (!_heretic.TryGetHereticComponent(args.User, out var heretic, out var mind))
            return;

        if (!heretic.CanBreakBlade)
        {
            var overrideEv = new HereticBladeBreakFailOverrideEvent(args.User);
            RaiseLocalEvent(mind, ref overrideEv);
            if (overrideEv.ShouldShatter)
                ShatterBlade(ent, args.User);
            else
                _popup.PopupEntity(Loc.GetString("heretic-blade-break-fail-message"), args.User, args.User);
            return;
        }

        if (!_ability.HasRandomTeleport(ent))
            return;

        var ev = new TeleportAttemptEvent();
        RaiseLocalEvent(args.User, ref ev);
        if (ev.Cancelled)
            return;

        _ability.RandomTeleportEntity(args.User, ent, sound: false);
        ShatterBlade(ent, args.User);
        _popup.PopupEntity(Loc.GetString("heretic-blade-use"), args.User, args.User);
        args.Handled = true;
    }

    private void ShatterBlade(Entity<HereticBladeComponent> ent, EntityUid user)
    {
        PredictedQueueDel(ent);
        _audio.PlayPredicted(ent.Comp.ShatterSound, user, user);
    }

    private void OnExamine(Entity<HereticBladeComponent> ent, ref ExaminedEvent args)
    {
        if (!_ability.HasRandomTeleport(ent))
            return;

        if (!_heretic.TryGetHereticComponent(args.Examiner, out var heretic, out _) || !heretic.CanBreakBlade)
            return;

        args.PushMarkup(Loc.GetString("heretic-blade-examine"));
    }

    private void OnMeleeHit(Entity<HereticBladeComponent> ent, ref MeleeHitEvent args)
    {
        if (!args.IsHit || !_heretic.TryGetHereticComponent(args.User, out var heretic, out _))
            return;

        var list = args.HitEntities.ToList();
        ApplyBladeHitEffects(ent, args.User, list, heretic);
        args.BonusDamage = ApplyBladeBonuses(ent, args.User, heretic, args.BaseDamage, args.BonusDamage, list);
    }

    private void OnBeforeThrowDamage(Entity<HereticBladeComponent> ent, ref BeforeDamageOtherOnHitEvent args)
    {
        if (args.Cancelled || args.User is not { } user)
            return;

        if (_heretic.TryGetHereticComponent(user, out var heretic, out _))
            args.BonusDamage = ApplyBladeBonuses(ent, user, heretic, args.BaseDamage, args.BonusDamage, new() { args.Target });
    }

    private void OnThrowHit(Entity<HereticBladeComponent> ent, ref ThrowDoHitEvent args)
    {
        if (args.Component.Thrower is not { } user || !HasComp<DamageOtherOnHitComponent>(ent) ||
            !_heretic.TryGetHereticComponent(user, out var heretic, out _))
            return;

        ApplyBladeHitEffects(ent, user, new List<EntityUid>() { args.Target }, heretic);
    }

    private void ApplyBladeHitEffects(Entity<HereticBladeComponent> ent,
        EntityUid user,
        IReadOnlyList<EntityUid> targets,
        HereticComponent heretic)
    {
        if (ent.Comp.Path is not { } path || path != heretic.CurrentPath)
            return;

        foreach (var hit in targets)
        {
            if (hit == user)
                continue;

            if (TryComp<HereticCombatMarkComponent>(hit, out var mark))
                _combatMark.ApplyMarkEffect(hit, mark, user);

            if (heretic.PathStage >= 7)
                ApplySpecialEffect(user, hit, ent);
        }
    }

    private DamageSpecifier ApplyBladeBonuses(Entity<HereticBladeComponent> ent,
        EntityUid user,
        HereticComponent heretic,
        DamageSpecifier baseDamage,
        DamageSpecifier bonusDamage,
        List<EntityUid> targets)
    {
        if (heretic.PathStage >= 7 && ent.Comp.BonusEvent is { } ev)
        {
            ev.User = user;
            ev.BonusDamage = bonusDamage;
            ev.BaseDamage = baseDamage;
            ev.HitEntities = targets;
            ev.PathStage = heretic.PathStage;
            RaiseLocalEvent(ent, (object) ev);
            return ev.BonusDamage;
        }

        return bonusDamage;
    }
    // Reserve end
}
