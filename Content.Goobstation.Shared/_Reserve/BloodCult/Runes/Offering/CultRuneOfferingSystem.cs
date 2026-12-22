// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared._Shitmed.Damage;
using Content.Shared._Shitmed.Targeting;
using Content.Goobstation.Shared.Bible;
using Content.Goobstation.Common.Religion;
using Content.Shared.Cuffs;
using Content.Shared.Damage.Systems;
using Content.Shared.Body.Systems;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Mind;
using Content.Shared.Mindshield.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.StatusEffect;
using Content.Shared.Stunnable;
using Content.Goobstation.Shared._Reserve.BloodCult.Constructs.SoulShard;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes.Revive;
using System.Linq;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Runes.Offering;

public sealed partial class CultRuneOfferingSystem : EntitySystem
{
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private SoulShardSystem _shard = default!;
    [Dependency] private CultRuneReviveSystem _runeRevive = default!;
    [Dependency] private DamageableSystem _damage = default!;
    [Dependency] private SharedBodySystem _gibbing = default!;
    [Dependency] private MobStateSystem _mob = default!;
    [Dependency] private SharedCuffableSystem _cuffable = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedMindSystem _mind = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private StatusEffectsSystem _status = default!;

    private static readonly EntProtoId Dagger = "BloodCultRitualDagger";
    private const string Muted = "Muted";

    [SubscribeLocalEvent]
    private void OnOfferingRuneInvoked(Entity<CultRuneOfferingComponent> ent, ref RuneInvokeEvent args)
    {
        var user = args.User;
        if (_cult.GetRule(user) is not { } rule)
            return;

        var targets = _cult.GetTargetsNearRune(ent, ent.Comp.OfferingRange);
        targets.RemoveWhere(uid => _cult.IsCultist(uid));

        if (targets.Count == 0)
        {
            args.Popup = Loc.GetString("cult-rune-no-victims");
            return;
        }

        var target = targets.First().Owner;
        // if the target is dead we should always sacrifice it.
        if (_mob.IsDead(target))
        {
            args.Handled = Sacrifice(rule, target, user);
            return;
        }

        var invokers = args.Invokers.Count;
        if (_mind.GetMind(target) == null ||
            target == rule.Comp.OfferingTarget ||
            HasComp<BibleUserComponent>(target) ||
            HasComp<MindShieldComponent>(target))
        {
            if (invokers < ent.Comp.AliveSacrificeInvokersAmount)
            {
                args.Popup = Loc.GetString("cult-rune-sacrifice-invokers", ("count", ent.Comp.AliveSacrificeInvokersAmount));
                return;
            }

            if (!Sacrifice(rule, target, user))
                return;
        }
        else
        {
            if (invokers < ent.Comp.ConvertInvokersAmount)
            {
                args.Popup = Loc.GetString("cult-rune-convert-invokers", ("count", ent.Comp.ConvertInvokersAmount));
                return;
            }

            if (!Convert(ent, rule, target, user))
            {
                args.Popup = Loc.GetString("cult-rune-convert-failed");
                return;
            }
        }

        args.Handled = true;
    }

    private bool Sacrifice(Entity<BloodCultRuleComponent> rule, EntityUid target, EntityUid user)
    {
        var hasMind = _mind.TryGetMind(target, out var mindId, out var mind);

        var pos = Transform(target).Coordinates;
        if (_gibbing.GibBody(target, gibOrgans: true).Count == 0)
            return false;

        var ev = new BloodCultSacrificedEvent(rule, target, user);
        RaiseLocalEvent(ref ev);

        if (!hasMind)
            return true;

        var shard = _shard.SpawnShard(pos, rule);
        _mind.TransferTo(mindId, shard, mind: mind);
        _mind.UnVisit(mindId);

        _runeRevive.AddCharges(rule, 1);
        return true;
    }

    private bool Convert(Entity<CultRuneOfferingComponent> rune, EntityUid rule, EntityUid target, EntityUid user)
    {
        if (!_cult.Convert(rule, target))
            return false;

        _stun.TryKnockdown(target, TimeSpan.FromSeconds(2f));
        _stun.TryUpdateParalyzeDuration(target, TimeSpan.FromSeconds(2f));

        _cuffable.TryUncuff(target, user);

        _status.TryRemoveStatusEffect(target, Muted);
        _damage.ChangeDamage(target, rune.Comp.ConvertHealing, ignoreResistances: true,
            targetPart: TargetBodyPart.All, canMiss: false, splitDamage: SplitDamageBehavior.None);

        // free
        var dagger = PredictedSpawnAtPosition(Dagger, Transform(rune).Coordinates);
        _hands.TryPickupAnyHand(target, dagger);

        return true;
    }
}

/// <summary>
/// Broadcast when a cultist sacrifices a mob.
/// </summary>
[ByRefEvent]
public record struct BloodCultSacrificedEvent(Entity<BloodCultRuleComponent> Rule, EntityUid Target, EntityUid User);
