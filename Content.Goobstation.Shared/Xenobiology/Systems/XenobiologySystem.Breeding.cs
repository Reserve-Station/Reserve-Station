// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Common.CCVar;
using Content.Shared.FixedPoint;
using Content.Goobstation.Server.Xenobiology;
using Content.Goobstation.Shared.Xenobiology.Components;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Hands.Components;
using Content.Shared.Nutrition.Components;
using Content.Shared.Random.Helpers;
using Robust.Shared.Containers; // Reserve edit: Trauma Xenobio
using Robust.Shared.Map; // Reserve edit: Trauma Xenobio
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using System.Security.Cryptography;

namespace Content.Goobstation.Shared.Xenobiology.Systems;

// This handles slime breeding and mutation.
public partial class XenobiologySystem
{
    [Dependency] private SharedBodySystem _body = default!;
    [Dependency] private StomachSystem _stomach = default!;
    [Dependency] private SlimeLatchSystem _latch = default!;
    [Dependency] private SharedSolutionContainerSystem _solutionContainer = default!;

    [Dependency] private MobGrowthSystem _growth = default!; // Reserve edit: Trauma Xenobio

    private List<EntityUid> _slimes = new();
    private EntityQuery<BloodstreamComponent> _bloodQuery;
    private List<Entity<SlimeComponent, MobGrowthComponent, HungerComponent>> _splitting = new();

    private void SubscribeBreeding()
    {
        SubscribeLocalEvent<PendingSlimeSpawnComponent, MapInitEvent>(OnPendingSlimeMapInit);
        SubscribeLocalEvent<PendingSlimeSpawnComponent, EntGotInsertedIntoContainerMessage>(OnPendingSlimeInserted); // Reserve edit: Trauma Xenobio
        SubscribeLocalEvent<SlimeComponent, MapInitEvent>(OnSlimeMapInit);

        _bloodQuery = GetEntityQuery<BloodstreamComponent>();
    }

    private void OnPendingSlimeMapInit(Entity<PendingSlimeSpawnComponent> ent, ref MapInitEvent args)
    {
        // Reserve edit start: Trauma Xenobio
        // Spawn menu previews have no map. TrySpawnInContainer also starts in nullspace.
        if (_net.IsServer && Transform(ent).MapID != MapId.Nullspace)
            SpawnPendingSlime(ent);
    }

    private void OnPendingSlimeInserted(Entity<PendingSlimeSpawnComponent> ent, ref EntGotInsertedIntoContainerMessage args)
    {
        if (!_net.IsServer || Transform(ent).MapID == MapId.Nullspace)
            return;

        // EntityTableContainerFill inserts an already initialized marker.
        if (ent.Comp.SpawnedSlime is { } slime)
        {
            if (!TerminatingOrDeleted(slime))
                _containerSystem.Insert(slime, args.Container);
            return;
        }

        if (LifeStage(ent) == EntityLifeStage.MapInitialized)
            SpawnPendingSlime(ent);
    }

    private void SpawnPendingSlime(Entity<PendingSlimeSpawnComponent> ent)
    {
        QueueDel(ent);
        if (SpawnSlime(ent, ent.Comp.BasePrototype, ent.Comp.Breed) is not { } slime)
            return;

        ent.Comp.SpawnedSlime = slime.Owner;
        // Reserve edit end: Trauma Xenobio

        var rand = SharedRandomExtensions.PredictedRandom(_timing, GetNetEntity(ent));

        var s = slime.Comp;
        // every xenobio slime copy is personalized. feel free to tweak it as you like
        // the rest of the shit such as inheritance is handled by SpawnSlime
        s.MutationChance *= rand.NextFloat(.5f, 1.5f);
        s.MaxOffspring += rand.Next(-1, 1);
        s.ExtractsProduced += rand.Next(0, 2);
        s.MitosisHunger *= rand.NextFloat(.75f, 1.2f);
        Dirty(slime);
    }

    private void OnSlimeMapInit(Entity<SlimeComponent> ent, ref MapInitEvent args)
    {
        ent.Comp.NextUpdateTime = _timing.CurTime + _updateInterval;
    }

    /// <summary>
    ///     Checks slime entity hunger threshholds, if the threshhold required by SlimeComponent is met -> DoMitosis.
    /// </summary>
    private void UpdateMitosis()
    {
        _splitting.Clear();
        var query = EntityQueryEnumerator<SlimeComponent, MobGrowthComponent, HungerComponent>();
        while (query.MoveNext(out var uid, out var slime, out var growthComp, out var hungerComp))
        {
            if (_timing.CurTime < slime.NextUpdateTime
                || _mobState.IsDead(uid)
                || growthComp.IsFirstStage)
                continue;

            _splitting.Add((uid, slime, growthComp, hungerComp));
            slime.NextUpdateTime = _timing.CurTime + _updateInterval;
        }

        foreach (var ent in _splitting)
        {
            if (_hunger.GetHunger(ent) > ent.Comp1.MitosisHunger - ent.Comp1.JitterDifference)
                _jitter.DoJitter(ent, TimeSpan.FromSeconds(1), true);

            if (_hunger.GetHunger(ent) < ent.Comp1.MitosisHunger)
                continue;

            DoMitosis(ent);
        }
    }

    /// <summary>
    ///     Handles slime mitosis.
    ///     For each offspring, a mutation is selected from their potential mutations.
    ///     If mutation is successful, the products of mitosis will have the new mutation.
    /// </summary>
    private void DoMitosis(Entity<SlimeComponent> ent)
    {
        var rand = SharedRandomExtensions.PredictedRandom(_timing, GetNetEntity(ent));
        var offspringCount = rand.Next(1, ent.Comp.MaxOffspring + 1);

        if (_net.IsServer) // no local entity for PlayPredicted and i dont trust this israelgpt slop anyway
            _audio.PlayPvs(ent.Comp.MitosisSound, ent);

        _slimes.Clear(); // Reserve edit: Trauma Xenobio - each parent has its own litter
        for (var i = 0; i < offspringCount; i++)
        {
            var selectedBreed = ent.Comp.Breed;

            if (rand.Prob(ent.Comp.MutationChance) && ent.Comp.PotentialMutations.Count > 0)
                selectedBreed = rand.Pick(ent.Comp.PotentialMutations);

            if (SpawnSlime(ent, ent.Comp.DefaultSlimeProto, selectedBreed) is { } sl)
            {
                // carries over generations. type shit.
                sl.Comp.Tamer = ent.Comp.Tamer;
                sl.Comp.MutationChance = ent.Comp.MutationChance;
                sl.Comp.MaxOffspring = ent.Comp.MaxOffspring;
                sl.Comp.ExtractsProduced = ent.Comp.ExtractsProduced;
                sl.Comp.Whitelist = ent.Comp.Whitelist;
                _slimes.Add(sl.Owner); // Reserve edit: Trauma Xenobio
                Dirty(sl);
            }
        }

        // Reserve edit start: Trauma Xenobio
        if (_net.IsServer && _slimes.Count > 0)
            TransferReagents(ent, _slimes);
        // Reserve edit end: Trauma Xenobio

        _containerSystem.EmptyContainer(ent.Comp.Stomach);
        _latch.Unlatch(ent);
        PredictedQueueDel(ent);
    }

    // Reserve edit start: Trauma Xenobio
    private void TransferReagents(EntityUid parent, List<EntityUid> offspring)
    {
        var food = new Solution();
        foreach (var stomach in _body.GetBodyOrganEntityComps<StomachComponent>(parent))
        {
            if (_solutionContainer.ResolveSolution(stomach.Owner, StomachSystem.DefaultSolutionName, ref stomach.Comp1.Solution, out var contents))
                food.AddSolution(contents, _proto);
        }

        var chemicals = new Solution();
        if (_bloodQuery.TryComp(parent, out var blood)
            && _solutionContainer.ResolveSolution(parent, blood.BloodSolutionName, ref blood.BloodSolution, out var solution))
        {
            // Each child already has its own blood. Only share the dissolved reagents.
            chemicals = solution.Clone();
            foreach (var reagent in blood.BloodReferenceSolution)
                chemicals.RemoveReagent(reagent.Reagent, chemicals.Volume, ignoreReagentData: true);
        }

        for (var i = 0; i < offspring.Count; i++)
        {
            var child = offspring[i];
            var remaining = offspring.Count - i;
            if (chemicals.Volume > 0 && _bloodQuery.TryComp(child, out var childBlood)
                && _solutionContainer.ResolveSolution(child, childBlood.BloodSolutionName, ref childBlood.BloodSolution))
                _solutionContainer.AddSolution(childBlood.BloodSolution.Value, chemicals.SplitSolution(chemicals.Volume / remaining));

            if (food.Volume <= 0)
                continue;

            foreach (var stomach in _body.GetBodyOrganEntityComps<StomachComponent>(child))
            {
                _stomach.TryTransferSolution(stomach.Owner, food.SplitSolution(food.Volume / remaining), stomach);
                break;
            }
        }
    }
    // Reserve edit end: Trauma Xenobio

    /// <summary>
    ///     Spawns a slime with a given mutation
    /// </summary>
    /// <param name="parent">The original entity.</param>
    /// <param name="newEntityProto">The proto of the entity being spawned.</param>
    /// <param name="selectedBreed">The selected breed of the entity.</param>
    public Entity<SlimeComponent>? SpawnSlime(EntityUid parent, [ForbidLiteral] EntProtoId newEntityProto, ProtoId<BreedPrototype> selectedBreed)
    {
        if (Deleted(parent) ||
            !_proto.Resolve(selectedBreed, out var newBreed))
            return null;

        var newEntityUid = PredictedSpawnNextToOrDrop(newEntityProto, parent, null, newBreed.Components);

        if (!TryComp<SlimeComponent>(newEntityUid, out var newSlime))
            return null;

        if (newSlime.ShouldHaveShader && newSlime.Shader != null)
            _appearance.SetData(newEntityUid, XenoSlimeVisuals.Shader, newSlime.Shader);

        _appearance.SetData(newEntityUid, XenoSlimeVisuals.Color, newSlime.SlimeColor);
        var breedName = Loc.GetString(newBreed.BreedName);
        // Reserve edit start: Trauma Xenobio
        if (TryComp<MobGrowthComponent>(newEntityUid, out var growth))
            _growth.SetBaseName((newEntityUid, growth), breedName);
        else if (_net.IsServer)
            _meta.SetEntityName(newEntityUid, breedName);
        // Reserve edit end: Trauma Xenobio

        return (newEntityUid, newSlime);
    }
}
