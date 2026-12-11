using Content.Server.Body.Components;
using Content.Shared._Reserve.Genetics.Abilities;
using Content.Shared._Reserve.Genetics.Mutations;

namespace Content.Server._Reserve.Genetics.Abilities;

/// <summary>
/// Multiplies the fields of the mutated mob's <see cref="ThermalRegulatorComponent"/> while one or more
/// <see cref="ThermalRegulatorMutationComponent"/> mutations are active, and puts the original values back afterwards.
/// </summary>
public sealed partial class ThermalRegulatorMutationSystem : EntitySystem
{
    private readonly Dictionary<EntityUid, (ThermalRegulatorValues Base, HashSet<EntityUid> Mutations)> _mobStates = new();
    private readonly Dictionary<EntityUid, EntityUid> _mutationTargets = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ThermalRegulatorMutationComponent, MutationAddedEvent>(OnAdded);
        SubscribeLocalEvent<ThermalRegulatorMutationComponent, MutationRemovedEvent>(OnRemoved);
        SubscribeLocalEvent<ThermalRegulatorMutationComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<ThermalRegulatorComponent, ComponentShutdown>(OnRegulatorShutdown);
    }

    private void OnAdded(Entity<ThermalRegulatorMutationComponent> ent, ref MutationAddedEvent args)
    {
        if (_mutationTargets.ContainsKey(ent.Owner))
            return; // already applied, don't stack on itself

        var target = args.Target.Owner;
        if (!TryComp<ThermalRegulatorComponent>(target, out var regulator))
            return; // mobs without a thermal regulator are unaffected

        if (!_mobStates.TryGetValue(target, out var state))
        {
            state = (new ThermalRegulatorValues(regulator), new HashSet<EntityUid>());
            _mobStates[target] = state;
        }

        state.Mutations.Add(ent.Owner);
        _mutationTargets[ent.Owner] = target;
        Recompute(regulator, state);
    }

    private void OnRemoved(Entity<ThermalRegulatorMutationComponent> ent, ref MutationRemovedEvent args)
    {
        RemoveMutation(ent.Owner);
    }

    private void OnShutdown(Entity<ThermalRegulatorMutationComponent> ent, ref ComponentShutdown args)
    {
        RemoveMutation(ent.Owner);
    }

    private void OnRegulatorShutdown(Entity<ThermalRegulatorComponent> ent, ref ComponentShutdown args)
    {
        if (!_mobStates.Remove(ent.Owner, out var state))
            return;

        foreach (var mutationUid in state.Mutations)
        {
            _mutationTargets.Remove(mutationUid);
        }
    }

    private void RemoveMutation(EntityUid mutationUid)
    {
        if (!_mutationTargets.Remove(mutationUid, out var target))
            return;

        if (!_mobStates.TryGetValue(target, out var state))
            return;

        state.Mutations.Remove(mutationUid);
        if (state.Mutations.Count == 0)
            _mobStates.Remove(target);

        if (!TerminatingOrDeleted(target) && TryComp<ThermalRegulatorComponent>(target, out var regulator))
            Recompute(regulator, state);
    }

    private void Recompute(
        ThermalRegulatorComponent regulator,
        (ThermalRegulatorValues Base, HashSet<EntityUid> Mutations) state)
    {
        var shivering = state.Base.Shivering;
        var sweating = state.Base.Sweating;
        var metabolism = state.Base.Metabolism;
        var regulation = state.Base.Regulation;

        foreach (var mutationUid in state.Mutations)
        {
            if (!TryComp<ThermalRegulatorMutationComponent>(mutationUid, out var mut))
                continue;

            shivering *= mut.Shivering;
            sweating *= mut.Sweating;
            metabolism *= mut.Metabolism;
            regulation *= mut.Regulation;
        }

        regulator.ShiveringHeatRegulation = shivering;
        regulator.SweatHeatRegulation = sweating;
        regulator.MetabolismHeat = metabolism;
        regulator.ImplicitHeatRegulation = regulation;
    }

    /// <summary>
    /// Snapshot of every field a thermal mutation can change.
    /// </summary>
    private readonly record struct ThermalRegulatorValues(
        float Shivering,
        float Sweating,
        float Metabolism,
        float Regulation)
    {
        public ThermalRegulatorValues(ThermalRegulatorComponent regulator)
            : this(regulator.ShiveringHeatRegulation,
                regulator.SweatHeatRegulation,
                regulator.MetabolismHeat,
                regulator.ImplicitHeatRegulation)
        {
        }
    }
}
