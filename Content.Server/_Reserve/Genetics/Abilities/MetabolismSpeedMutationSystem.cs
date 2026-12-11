using Content.Server.Body.Components;
using Content.Server.Body.Systems;
using Content.Shared.Body.Events;
using Content.Shared.Body.Organ;
using Content.Shared.Body.Systems;
using Content.Shared._Reserve.Genetics.Abilities;
using Content.Shared._Reserve.Genetics.Mutations;

namespace Content.Server._Reserve.Genetics.Abilities;

public sealed partial class MetabolismSpeedMutationSystem : EntitySystem
{
    [Dependency] private readonly SharedBodySystem _body = default!;
    [Dependency] private readonly EntityQuery<MetabolizerComponent> _query = default!;
    [Dependency] private readonly EntityQuery<MutatableComponent> _mutatableQuery = default!;
    [Dependency] private readonly EntityQuery<MetabolismSpeedMutationComponent> _speedQuery = default!;
    [Dependency] private readonly EntityQuery<OrganComponent> _organQuery = default!;

    private readonly Dictionary<EntityUid, (float BaseMultiplier, Dictionary<EntityUid, (EntityUid Mob, float Bonus)> Applied)> _metabolizers = new();
    private readonly Dictionary<EntityUid, (EntityUid Mob, HashSet<EntityUid> Targets)> _mutationTargets = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MetabolismSpeedMutationComponent, MutationAddedEvent>(OnAdded);
        SubscribeLocalEvent<MetabolismSpeedMutationComponent, MutationRemovedEvent>(OnRemoved);
        SubscribeLocalEvent<MetabolismSpeedMutationComponent, ComponentShutdown>(OnShutdown);

        SubscribeLocalEvent<MetabolizerComponent, OrganAddedToBodyEvent>(OnOrganAdded);
        SubscribeLocalEvent<MetabolizerComponent, OrganRemovedFromBodyEvent>(OnOrganRemoved);
        SubscribeLocalEvent<MutatableComponent, ApplyMetabolicMultiplierEvent>(
            OnApplyMetabolicMultiplier,
            after: new[] { typeof(BodySystem), typeof(MetabolizerSystem) });
        SubscribeLocalEvent<MetabolizerComponent, ComponentShutdown>(OnMetabolizerShutdown);
    }

    private void OnShutdown(Entity<MetabolismSpeedMutationComponent> ent, ref ComponentShutdown args)
    {
        RestoreModifiers(ent.Owner);
    }

    private void OnRemoved(Entity<MetabolismSpeedMutationComponent> ent, ref MutationRemovedEvent args)
    {
        RestoreModifiers(ent.Owner);
    }

    private void OnMetabolizerShutdown(Entity<MetabolizerComponent> ent, ref ComponentShutdown args)
    {
        if (!_metabolizers.Remove(ent.Owner, out var state))
            return;

        foreach (var mutationUid in state.Applied.Keys)
        {
            if (_mutationTargets.TryGetValue(mutationUid, out var tracked))
                tracked.Targets.Remove(ent.Owner);
        }
    }

    private void OnApplyMetabolicMultiplier(Entity<MutatableComponent> ent, ref ApplyMetabolicMultiplierEvent args)
    {
        if (_query.TryComp(ent, out var mobComp) && _metabolizers.TryGetValue(ent.Owner, out var mobState))
        {
            mobState.BaseMultiplier = args.Multiplier;
            _metabolizers[ent.Owner] = mobState;
            Recompute(mobComp, mobState);
        }

        foreach (var organ in _body.GetBodyOrganEntityComps<MetabolizerComponent>(ent.Owner))
        {
            if (!_metabolizers.TryGetValue(organ.Owner, out var organState))
                continue;

            organState.BaseMultiplier = args.Multiplier;
            _metabolizers[organ.Owner] = organState;
            Recompute(organ.Comp1, organState);
        }
    }

    private void OnOrganAdded(Entity<MetabolizerComponent> ent, ref OrganAddedToBodyEvent args)
    {
        if (!_mutatableQuery.TryComp(args.Body, out var mutatable))
            return;

        foreach (var mutUid in mutatable.Mutations.Values)
        {
            if (_speedQuery.TryComp(mutUid, out var speed) && _mutationTargets.TryGetValue(mutUid, out var tracked))
                ApplyBonus((mutUid, speed), args.Body, tracked.Targets, ent.Owner, ent.Comp);
        }
    }

    private void OnOrganRemoved(Entity<MetabolizerComponent> ent, ref OrganRemovedFromBodyEvent args)
    {
        if (!_metabolizers.TryGetValue(ent.Owner, out var state))
            return;

        var toRemove = new List<EntityUid>();
        foreach (var (mutUid, info) in state.Applied)
        {
            if (info.Mob == args.OldBody)
                toRemove.Add(mutUid);
        }

        foreach (var mutUid in toRemove)
        {
            state.Applied.Remove(mutUid);
            if (_mutationTargets.TryGetValue(mutUid, out var tracked))
                tracked.Targets.Remove(ent.Owner);
        }

        if (state.Applied.Count == 0)
            _metabolizers.Remove(ent.Owner);

        if (!TerminatingOrDeleted(ent))
            Recompute(ent.Comp, state);
    }

    private void RestoreModifiers(EntityUid mutationUid)
    {
        if (!_mutationTargets.Remove(mutationUid, out var tracked))
            return;

        foreach (var targetUid in tracked.Targets)
        {
            if (!_metabolizers.TryGetValue(targetUid, out var state))
                continue;

            state.Applied.Remove(mutationUid);
            if (state.Applied.Count == 0)
                _metabolizers.Remove(targetUid);

            if (TerminatingOrDeleted(targetUid) || !_query.TryComp(targetUid, out var comp))
                continue;

            if (targetUid != tracked.Mob && (!_organQuery.TryComp(targetUid, out var organ) || organ.Body != tracked.Mob))
                continue;

            Recompute(comp, state);
        }
    }

    private void OnAdded(Entity<MetabolismSpeedMutationComponent> ent, ref MutationAddedEvent args)
    {
        if (_mutationTargets.ContainsKey(ent.Owner))
            return;

        var uid = args.Target.Owner;
        var targets = new HashSet<EntityUid>();
        _mutationTargets[ent.Owner] = (uid, targets);

        // Speeding up metabolism means decreasing the update interval.
        // Some mobs like dragon have metabolizer on the mob itself, not organs.
        if (_query.TryComp(uid, out var mobComp))
            ApplyBonus(ent, uid, targets, uid, mobComp);

        foreach (var organ in _body.GetBodyOrganEntityComps<MetabolizerComponent>(uid))
        {
            ApplyBonus(ent, uid, targets, organ.Owner, organ.Comp1);
        }
    }

    private void ApplyBonus(
        Entity<MetabolismSpeedMutationComponent> ent,
        EntityUid mob,
        HashSet<EntityUid> targets,
        EntityUid targetUid,
        MetabolizerComponent comp)
    {
        if (!_metabolizers.TryGetValue(targetUid, out var state))
        {
            state = (comp.UpdateIntervalMultiplier, new Dictionary<EntityUid, (EntityUid Mob, float Bonus)>());
            _metabolizers[targetUid] = state;
        }

        state.Applied[ent.Owner] = (mob, ent.Comp.Bonus);
        targets.Add(targetUid);
        Recompute(comp, state);
    }

    private static void Recompute(
        MetabolizerComponent comp,
        (float BaseMultiplier, Dictionary<EntityUid, (EntityUid Mob, float Bonus)> Applied) state)
    {
        var totalBonus = 0f;
        foreach (var entry in state.Applied.Values)
        {
            totalBonus += entry.Bonus;
        }

        comp.UpdateIntervalMultiplier = state.Applied.Count == 0
            ? state.BaseMultiplier
            : MathF.Max(0.1f, state.BaseMultiplier - totalBonus);
    }
}
