// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared._Shitmed.Damage;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Body.Components;
using Content.Shared.ActionBlocker;
using Content.Goobstation.Shared._Reserve.BloodCult.Deconvert;
using Content.Shared.Body.Systems;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.FixedPoint;
using Content.Shared.Fluids.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.IdentityManagement;
using Content.Shared.Interaction;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Timing;
using Content.Goobstation.Shared._Reserve.BloodCult.Spells;
using Content.Goobstation.Shared._Reserve.BloodCult.UI;
using Content.Goobstation.Shared._Reserve.BloodCult.TouchSpells;
using Content.Shared._Goobstation.Wizard.ArcaneBarrage;
using Robust.Shared.Timing;
using Content.Goobstation.Common.Physics;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map.Components;

namespace Content.Goobstation.Shared._Reserve.BloodCult.BloodRites;

public sealed partial class BloodRitesSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private UseDelaySystem _delay = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private IGameTiming _timing = default!;

    private readonly Dictionary<(EntityUid, NetEntity), (TimeSpan Until, ComplexJointVisualsData Data)> _beams = new();
    private readonly List<(EntityUid, NetEntity)> _expiredBeams = new();

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        foreach (var (key, entry) in _beams)
        {
            if (entry.Until <= _timing.CurTime || TerminatingOrDeleted(key.Item1))
                _expiredBeams.Add(key);
        }
        foreach (var key in _expiredBeams)
        {
            RemoveBeam(key);
        }
        _expiredBeams.Clear();
    }
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private SharedBloodstreamSystem _blood = default!;
    [Dependency] private DamageableSystem _damage = default!;
    [Dependency] private MobStateSystem _mob = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedSolutionContainerSystem _solution = default!;
    [Dependency] private EntityQuery<BloodstreamComponent> _bloodQuery = default!;
    [Dependency] private EntityQuery<MapGridComponent> _gridQuery = default!;

    private readonly HashSet<Entity<PuddleComponent>> _puddles = new();

    private static readonly FixedPoint2 BloodDrainLimit = FixedPoint2.New(50);
    private static readonly ProtoId<ReagentPrototype>[] BloodReagents =
    [
        "Blood",
        "AmmoniaBlood",
        "InsectBlood",
        "CopperBlood",
        "ZombieBlood",
        "AlienBlood",
        "BlackBlood",
        "BloodChangeling",
    ];

    [SubscribeLocalEvent]
    private void OnPuddleDrain(Entity<PuddleComponent> ent, ref BloodRitesDrainEvent args)
    {
        if (args.Handled)
            return;

        var rites = args.Rites;
        var user = args.User;

        var amount = DrainPuddle(rites, ent);
        if (amount <= FixedPoint2.Zero)
            return;

        args.Handled = true;
        if (_net.IsServer)
            _popup.PopupEntity(Loc.GetString("cult-rites-puddle", ("amount", amount.ToString())), user, user);
        PlayExtractSound(rites, user);
        rites.Comp.StoredBlood += amount;
        Dirty(rites);
    }

    [SubscribeLocalEvent]
    private void OnBloodstreamDrain(Entity<BloodstreamComponent> ent, ref BloodRitesDrainEvent args)
    {
        if (args.Handled)
            return;

        var rites = args.Rites;
        var user = args.User;

        var ev = new BloodRitesExtractDoAfterEvent();
        var time = rites.Comp.BloodExtractionTime;
        var doAfterArgs = new DoAfterArgs(EntityManager, user, time, ev, eventTarget: rites, target: ent, used: rites)
        {
            BreakOnMove = true,
            BreakOnDamage = true
        };

        // The completion event can run immediately for an instant do-after.
        rites.Comp.Extracting = true;
        args.Handled = _doAfter.TryStartDoAfter(doAfterArgs);
        if (!args.Handled)
            rites.Comp.Extracting = false;
        Dirty(rites);

        if (rites.Comp.Extracting)
            BeamEffect(rites, ent, true);
    }

    [SubscribeLocalEvent]
    private void OnOrbDrain(Entity<BloodOrbComponent> ent, ref BloodRitesDrainEvent args)
    {
        if (args.Handled)
            return;

        var rites = args.Rites;
        var user = args.User;

        var amount = FixedPoint2.Min(ent.Comp.StoredBlood, rites.Comp.BloodExtractionAmount);
        if (amount <= FixedPoint2.Zero)
            return;

        if (_net.IsServer)
            _popup.PopupEntity(Loc.GetString("cult-rites-orb", ("amount", amount.ToString())), user, user);
        PlayExtractSound(rites, user);
        ent.Comp.StoredBlood -= amount;
        rites.Comp.StoredBlood += amount;
        Dirty(rites);
        Dirty(ent);
        if (ent.Comp.StoredBlood <= FixedPoint2.Zero)
            QueueDel(ent);
        else
            BeamEffect(rites, ent, true);
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnExamined(Entity<BloodRitesAuraComponent> rites, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString("cult-rites-stored", ("amount", rites.Comp.StoredBlood.ToString())));
    }

    [SubscribeLocalEvent]
    private void OnAfterInteract(EntityUid uid, BloodRitesAuraComponent component, AfterInteractEvent args)
    {
        Entity<BloodRitesAuraComponent> rites = (uid, component);
        var user = args.User;
        if (args.Handled || !args.CanReach || !CanUseRites(rites, user) ||
            args.Target is not { } target ||
            target == user ||
            rites.Comp.Extracting ||
            _cult.IsCultist(target) || // no stabbing your fellow cultists
            _delay.IsDelayed(rites.Owner))
            return;

        var ev = new BloodRitesDrainEvent(rites, user);
        RaiseLocalEvent(target, ref ev);
        if (!ev.Handled)
            return;

        _delay.TryResetDelay(rites.Owner);
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnDoAfter(Entity<BloodRitesAuraComponent> rites, ref BloodRitesExtractDoAfterEvent args)
    {
        if (args.Handled || !rites.Comp.Extracting)
            return;

        args.Handled = true;
        rites.Comp.Extracting = false;
        Dirty(rites);
        if (args.Target is { } source)
            RemoveBeam((source, GetNetEntity(rites.Owner)));

        if (args.Cancelled ||
            args.Target is not { } target || !CanUseRites(rites, args.User) || _cult.IsCultist(target))
            return;

        var user = args.User;
        var name = Identity.Name(target, EntityManager);
        var blood = DrainBlood(target);
        if (blood <= FixedPoint2.Zero)
        {
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-rites-drain-failed", ("name", name)), user, user);
            return;
        }

        rites.Comp.StoredBlood += blood;
        Dirty(rites);
        if (_net.IsServer)
            _popup.PopupEntity(Loc.GetString("cult-rites-drain", ("amount", blood.ToString()), ("name", name)), user, user);
        PlayExtractSound(rites, user);
    }

    [SubscribeLocalEvent]
    private void OnCultistHeal(Entity<BloodRitesAuraComponent> rites, ref TouchSpellUsedEvent args)
    {
        if (rites.Comp.Extracting || _delay.IsDelayed(rites.Owner))
            return;

        var user = args.User;
        var target = args.Target;

        if (!CanUseRites(rites, user) || !CanHeal(target, user))
            return;

        if (_bloodQuery.TryComp(target, out var bloodstream))
        {
            args.Invoke |= RestoreBloodLevel(rites, user, (target, bloodstream));
        }

        if (TryComp(target, out DamageableComponent? damageable))
        {
            args.Invoke |= Heal(rites, user, (target, damageable));
        }

        if (args.Invoke)
        {
            _delay.TryResetDelay(rites.Owner);
            if (target != user)
                BeamEffect(rites, target, false);
        }
    }

    [SubscribeLocalEvent]
    private void OnRitesMessage(Entity<BloodRitesAuraComponent> rites, ref BloodRitesMessage args)
    {
        var id = args.SelectedProto;
        if (TerminatingOrDeleted(rites) || rites.Comp.Extracting || !CanUseRites(rites, args.Actor)
            || !rites.Comp.Crafts.TryGetValue(id, out var cost) || rites.Comp.StoredBlood < cost
            || !_hands.IsHolding(args.Actor, rites, out var hand))
            return; // malf client

        rites.Comp.StoredBlood -= cost; // incase multiple messages in the same tick ?!
        Dirty(rites);

        var remaining = rites.Comp.StoredBlood;

        Del(rites.Owner);

        var user = args.Actor;
        var item = PredictedSpawnNextToOrDrop(args.SelectedProto, user);
        // The menu can remain open when a different hand becomes active. Replace the aura in its own hand.
        if (!_hands.TryPickup(user, item, hand, checkActionBlocker: false)
            && HasComp<DeleteOnDropAttemptComponent>(item))
        {
            // Magical hand-bound products must not become loose, transferable items.
            Del(item);
            return;
        }

        var ev = new BloodRitesItemCreatedEvent(cost, remaining);
        RaiseLocalEvent(item, ref ev);
    }

    private bool Heal(Entity<BloodRitesAuraComponent> rites, EntityUid user, Entity<DamageableComponent?> target)
    {
        if (rites.Comp.StoredBlood <= FixedPoint2.Zero)
        {
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-rites-empty"), rites, user, PopupType.SmallCaution);
            return false;
        }

        if (!Resolve(target, ref target.Comp, false))
            return false;
        var damage = _damage.GetDamage((target, target.Comp));
        var totalDamage = damage.GetTotal();
        if (totalDamage == 0)
            return false;

        var multiplier = rites.Comp.HealRatio;
        if (target.Owner == user)
            multiplier *= rites.Comp.SelfHealRatio;

        var bloodCost = totalDamage * multiplier;
        if (bloodCost > rites.Comp.StoredBlood)
            bloodCost = rites.Comp.StoredBlood;

        var healingLeft = bloodCost / multiplier;

        foreach (var (type, value) in damage.DamageDict)
        {
            if (!ProtoMan.TryIndex<DamageTypePrototype>(type, out var damageType))
                continue;

            var toHeal = value;
            if (toHeal > healingLeft)
                toHeal = healingLeft;

            _damage.ChangeDamage(target, new DamageSpecifier(damageType, -toHeal),
                targetPart: TargetBodyPart.All,
                splitDamage: SplitDamageBehavior.SplitEnsureAllDamaged,
                ignoreBlockers: true);

            healingLeft -= toHeal;
            if (healingLeft == 0)
                break;
        }

        rites.Comp.StoredBlood -= bloodCost;
        Dirty(rites);
        return true;
    }

    private bool CanUseRites(EntityUid rites, EntityUid user)
        => _cult.IsCultist(user) && _hands.IsHolding(user, rites)
            && _blocker.CanConsciouslyPerformAction(user) && !HasComp<BloodCultDeconvertComponent>(user);

    private bool CanHeal(EntityUid target, EntityUid user)
    {
        if (!_cult.IsCultist(target) || _cult.GetRule(user)?.Owner != _cult.GetRule(target)?.Owner)
            return false;

        if (_mob.IsDead(target))
        {
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("blood-rites-heal-dead"), target, user);
            return false;
        }

        return true;
    }

    private bool RestoreBloodLevel(
        Entity<BloodRitesAuraComponent> rites,
        EntityUid user,
        Entity<BloodstreamComponent> target
    )
    {
        if (target.Comp.BloodSolution is not { } sol)
            return false;

        var missingBlood = FixedPoint2.Max(FixedPoint2.Zero, target.Comp.BloodReferenceSolution.Volume - GetBloodVolume(target));
        if (missingBlood <= FixedPoint2.Zero)
            return false;

        if (rites.Comp.StoredBlood <= FixedPoint2.Zero)
        {
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-rites-empty"), rites, user, PopupType.SmallCaution);
            return false;
        }

        var multiplier = rites.Comp.BloodRegenerationRatio;
        if (target.Owner == user)
            multiplier *= rites.Comp.SelfHealRatio;

        var bloodCost = missingBlood * multiplier;
        if (bloodCost > rites.Comp.StoredBlood)
            bloodCost = rites.Comp.StoredBlood;

        _blood.TryModifyBleedAmount(target.AsNullable(), -3);
        _blood.TryModifyBloodLevel(target.AsNullable(), bloodCost / multiplier);

        rites.Comp.StoredBlood -= bloodCost;
        Dirty(rites);
        return true;
    }

    /// <summary>
    /// Drains 50u of blood from a mob.
    /// Returns the volume of blood removed.
    /// </summary>
    private FixedPoint2 GetBloodVolume(Entity<BloodstreamComponent> ent)
    {
        if (!_solution.TryGetSolution(ent.Owner, ent.Comp.BloodSolutionName, out _, out var solution))
            return FixedPoint2.Zero;
        var volume = FixedPoint2.Zero;
        foreach (var (reagent, _) in ent.Comp.BloodReferenceSolution)
            volume += solution.GetTotalPrototypeQuantity(reagent.Prototype);
        return volume;
    }

    private FixedPoint2 DrainBlood(EntityUid uid)
    {
        if (!_bloodQuery.TryComp(uid, out var blood))
            return FixedPoint2.Zero;

        var ent = (uid, blood);
        var start = GetBloodVolume(ent);
        _blood.TryModifyBloodLevel(ent, -BloodDrainLimit);
        var end = GetBloodVolume(ent);
        return FixedPoint2.Max(FixedPoint2.Zero, start - end);
    }

    /// <summary>
    /// Drains blood from puddle and neighboring puddles
    /// Returns the volume of blood removed
    /// </summary>
    private FixedPoint2 DrainPuddle(Entity<BloodRitesAuraComponent> rites, EntityUid uid)
    {
        var xform = Transform(uid);
        var coords = xform.Coordinates;

        if (xform.GridUid is not { } gridUid || !_gridQuery.TryComp(gridUid, out var grid))
            return FixedPoint2.Zero;

        var tile = _map.CoordinatesToTile(gridUid, grid, coords);

        var drainedBlood = FixedPoint2.Zero;

        _puddles.Clear();
        _lookup.GetLocalEntitiesIntersecting(gridUid, tile, _puddles, 0.7f, flags: LookupFlags.Uncontained);
        foreach (var puddle in _puddles)
        {
            if (!_solution.TryGetDrawableSolution(puddle.Owner, out var ent, out var sol))
                continue;

            var blood = sol.SplitSolutionWithOnly(BloodDrainLimit, BloodReagents);
            if (blood.Volume > FixedPoint2.Zero)
                PredictedSpawnAtPosition(rites.Comp.PuddleDrainEffect, Transform(puddle).Coordinates);
            _solution.UpdateChemicals(ent.Value);
            drainedBlood += blood.Volume;
        }

        if (drainedBlood == FixedPoint2.Zero)
            return FixedPoint2.Zero;

        var beamEnt = PredictedSpawnAtPosition(rites.Comp.PuddleDrainBeamEntity, coords);
        BeamEffect(rites, beamEnt, true);
        return drainedBlood;
    }

    private void BeamEffect(Entity<BloodRitesAuraComponent> ent, EntityUid target, bool reversed)
    {
        var origin = reversed ? target : ent.Owner;
        var end = reversed ? ent.Owner : target;
        var joint = EnsureComp<ComplexJointVisualsComponent>(origin);
        var net = GetNetEntity(end);
        if (joint.Data.TryGetValue(net, out var existing) && existing.Id != "bloodrites")
            return;

        var data = new ComplexJointVisualsData("bloodrites", ent.Comp.JointSprite, Color.White,
            creationTime: _timing.CurTime);
        joint.Data[net] = data;
        _beams[(origin, net)] = (_timing.CurTime + ent.Comp.JointDuration, data);
        Dirty(origin, joint);
    }

    private void RemoveBeam((EntityUid, NetEntity) key)
    {
        if (!_beams.Remove(key, out var entry)
            || !TryComp<ComplexJointVisualsComponent>(key.Item1, out var joint)
            || !joint.Data.TryGetValue(key.Item2, out var data)
            || data != entry.Data)
            return;

        joint.Data.Remove(key.Item2);
        Dirty(key.Item1, joint);
    }

    private void PlayExtractSound(Entity<BloodRitesAuraComponent> rites, EntityUid user)
    {
        _audio.PlayPredicted(rites.Comp.BloodExtractSound, rites, user);
    }
}
