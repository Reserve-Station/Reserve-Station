// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Goobstation.Common.Religion;
using Content.Goobstation.Shared.Religion;
using Content.Goobstation.Shared.Religion.Nullrod;
using Content.Shared.ActionBlocker;
using Content.Shared.Humanoid;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs.Components;
using Content.Shared.Roles;
using Content.Goobstation.Shared._Reserve.BloodCult.Components;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult.Spells;
using Content.Goobstation.Shared._Reserve.Roles;
using Robust.Shared.Player;

namespace Content.Goobstation.Shared._Reserve.BloodCult;

public abstract partial class BloodCultSystem : EntitySystem
{
    [Dependency] protected SharedRoleSystem Role = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedPvsOverrideSystem _pvsOverride = default!;
    [Dependency] private EntityQuery<BloodCultistComponent> _cultistQuery = default!;
    [Dependency] private EntityQuery<BloodCultLeaderComponent> _leaderQuery = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private EntityQuery<ActorComponent> _actorQuery = default!;
    [Dependency] private EntityQuery<BloodCultMemberComponent> _query = default!;
    [Dependency] private EntityQuery<BloodCultRuleComponent> _ruleQuery = default!;
    [Dependency] private EntityQuery<MindContainerComponent> _mcQuery = default!;

    private HashSet<Entity<BloodCultMemberComponent>> _cultists = new();
    private HashSet<Entity<HumanoidAppearanceComponent>> _targets = new();
    private HashSet<Entity<MobStateComponent>> _mobs = new();

    [SubscribeLocalEvent]
    private void OnPlayerAttached(Entity<BloodCultMemberComponent> ent, ref PlayerAttachedEvent args)
    {
        if (TerminatingOrDeleted(ent.Comp.Rule))
        {
            Log.Error($"{ToPrettyString(ent)} didn't have a valid rule set!");
            return;
        }

        _pvsOverride.AddSessionOverride(ent.Comp.Rule, args.Player);
        if (_net.IsServer)
            RefreshCultNetworkVisibility(ent.Comp.Rule);
    }

    private void RefreshCultNetworkVisibility(EntityUid rule)
    {
        // Resend session-specific states that were filtered before joining this cult.
        var query = EntityQueryEnumerator<BloodCultMemberComponent>();
        foreach (var ent in query)
        {
            if (ent.Comp.Rule != rule)
                continue;

            Dirty(ent);

            if (_cultistQuery.TryComp(ent, out var cultist))
                Dirty(ent, cultist);

            if (_leaderQuery.TryComp(ent, out var leader))
                Dirty(ent, leader);
        }
    }

    [SubscribeLocalEvent]
    private void OnPlayerDetached(Entity<BloodCultMemberComponent> ent, ref PlayerDetachedEvent args)
    {
        _pvsOverride.RemoveSessionOverride(ent.Comp.Rule, args.Player);
    }

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<BloodCultMemberComponent> ent, ref MapInitEvent args)
    {
        if (!HasComp<WeakToHolyComponent>(ent))
        {
            EnsureComp<WeakToHolyComponent>(ent);
            ent.Comp.GrantedWeakToHoly = true;
        }
    }

    [SubscribeLocalEvent]
    private void OnShutdown(Entity<BloodCultMemberComponent> ent, ref ComponentShutdown args)
    {
        if (_actorQuery.TryComp(ent, out var actor))
            _pvsOverride.RemoveSessionOverride(ent.Comp.Rule, actor.PlayerSession);
        if (_ruleQuery.TryComp(ent.Comp.Rule, out var rule))
            rule.Constructs.RemoveAll(uid => uid == ent.Owner);
        if (ent.Comp.GrantedWeakToHoly && !TerminatingOrDeleted(ent))
            RemComp<WeakToHolyComponent>(ent);
    }

    [SubscribeLocalEvent]
    private void OnPentagramTakeHoly(Entity<PentagramComponent> ent, ref DamageUnholyEvent args)
    {
        args.ShouldTakeHoly = true;
    }

    /// <summary>
    /// Get the gamerule associated with an entity belonging to the cult.
    /// </summary>
    public Entity<BloodCultRuleComponent>? GetRule(EntityUid mob)
    {
        if (_mcQuery.CompOrNull(mob)?.Mind is { } mind && Exists(mind))
            return MindGetRule(mind);

        return _query.CompOrNull(mob)?.Rule is { } rule && _ruleQuery.TryComp(rule, out var ruleComp)
            ? (rule, ruleComp)
            : null;
    }

    /// <summary>
    /// Returns true if a player is a blood cultist, leader or construct.
    /// </summary>
    public bool IsCultist(EntityUid uid)
        => GetRole(uid) != null;

    /// <summary>
    /// Returns true if a mind is a blood cultist, leader or construct.
    /// </summary>
    public bool IsMindCultist(EntityUid mind)
        => MindGetRole(mind) != null;

    public Entity<BloodCultistRoleComponent>? GetRole(EntityUid uid)
        => _mcQuery.CompOrNull(uid)?.Mind is {} mind && mind.Valid ? MindGetRole(mind) : null;

    public Entity<BloodCultistRoleComponent>? MindGetRole(EntityUid mind)
        => Role.MindHasRole<BloodCultistRoleComponent>(mind, out var role)
            ? (role.Value.Owner, role.Value.Comp2)
            : null;

    public Entity<BloodCultRuleComponent>? MindGetRule(EntityUid mind)
        => MindGetRole(mind)?.Comp.Rule is { } rule && _ruleQuery.TryComp(rule, out var ruleComp)
            ? (rule, ruleComp)
            : null;

    public Entity<BloodCultSpellsComponent>? GetSpells(EntityUid uid)
        => _mcQuery.CompOrNull(uid)?.Mind is {} mind && TryComp<BloodCultSpellsComponent>(mind, out var comp)
            ? (mind, comp)
            : null;

    public EntityUid? GetTarget(EntityUid member)
        => GetRule(member)?.Comp.OfferingTarget;

    /// <summary>
    /// Returns true if a cult's target was sacraficed.
    /// </summary>
    public bool TargetKilled(EntityUid member)
        => GetRule(member)?.Comp.TargetSacrificed ?? false;

    public virtual bool Convert(EntityUid rule, EntityUid target)
        => false;

    public virtual void Deconvert(EntityUid target)
    {
    }

    public virtual void ConvertConstruct(EntityUid rule, EntityUid target)
    {
    }

    public virtual void DeconvertConstruct(EntityUid target)
    {
    }

    /// <summary>
    /// Gets all cultists/construct players near a rune that are able to invoke a rune.
    /// The hashset returned is reused between calls, do not store it.
    /// </summary>
    public HashSet<Entity<BloodCultMemberComponent>> GetRuneInvokers(EntityUid rune, float range)
    {
        var cultists = GetCultistsNearRune(rune, range);
        // have to be awake and able to speak to invoke a rune
        var rule = GetRule(rune)?.Owner;
        _cultists.RemoveWhere(uid => rule == null || GetRule(uid)?.Owner != rule || !IsCultist(uid)
            || !_actorQuery.HasComp(uid) || !_blocker.CanConsciouslyPerformAction(uid) || !_blocker.CanSpeak(uid));
        return _cultists;
    }

    /// <summary>
    /// Gets all cultists/construct players near a rune including dead, ssd, etc.
    /// The hashset returned is reused between calls, do not store it.
    /// </summary>
    public HashSet<Entity<BloodCultMemberComponent>> GetCultistsNearRune(EntityUid rune, float range)
    {
        var pos = Transform(rune).Coordinates;
        _cultists.Clear();
        _lookup.GetEntitiesInRange(pos, range, _cultists);
        var rule = GetRule(rune)?.Owner;
        _cultists.RemoveWhere(uid => rule == null || GetRule(uid)?.Owner != rule || !IsCultist(uid));
        return _cultists;
    }

    /// <summary>
    /// Gets all the humanoids (and monkeys/scurrets) near a rune.
    /// This will include cultists.
    /// The hashset returned is reused between calls, do not store it.
    /// </summary>
    public HashSet<Entity<HumanoidAppearanceComponent>> GetTargetsNearRune(EntityUid rune, float range)
    {
        var pos = Transform(rune).Coordinates;
        _targets.Clear();
        _lookup.GetEntitiesInRange(pos, range, _targets);
        return _targets;
    }

    /// <summary>
    /// Gets all constructs near a rune.
    /// </summary>
    public HashSet<Entity<MobStateComponent>> GetMobsNearRune(EntityUid rune, float range)
    {
        var pos = Transform(rune).Coordinates;
        _mobs.Clear();
        _lookup.GetEntitiesInRange(pos, range, _mobs);
        return _mobs;
    }

    /// <summary>
    /// Set a cultist's gamerule and network it to them.
    /// </summary>
    public void SetCultRule(EntityUid mob, EntityUid rule)
    {
        if (!_ruleQuery.TryComp(rule, out var ruleComp))
        {
            Log.Error($"Tried to set cult rule of {ToPrettyString(mob)} to bad entity {ToPrettyString(rule)}");
            return;
        }

        var comp = EnsureComp<BloodCultMemberComponent>(mob);
        comp.Rule = rule;
        Dirty(mob, comp);

        if (_actorQuery.TryComp(mob, out var actor))
            _pvsOverride.AddSessionOverride(rule, actor.PlayerSession);
        if (GetRole(mob) is { } role)
        {
            role.Comp.Rule = rule;
            Dirty(role);
            if (_net.IsServer)
                RefreshCultNetworkVisibility(rule);
        }

        var ev = new CultAssignedEvent((rule, ruleComp));
        RaiseLocalEvent(mob, ref ev);
    }

    /// <summary>
    /// Copy a cult member's cult rule to another entity.
    /// </summary>
    public void CopyMember(Entity<BloodCultMemberComponent?> src, Entity<BloodCultMemberComponent?> dest)
    {
        if (!_query.Resolve(src, ref src.Comp))
            return;

        dest.Comp ??= EnsureComp<BloodCultMemberComponent>(dest);
        SetCultRule(dest, src.Comp.Rule);
    }
}

/// <summary>
/// Raised on an entity after its cult gamerule is set.
/// </summary>
[ByRefEvent]
public record struct CultAssignedEvent(Entity<BloodCultRuleComponent> Rule);
