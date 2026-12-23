// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Shared.Xenobiology.Components;
using Content.Shared.Nutrition.Components;
using Content.Shared.Random.Helpers;
using Robust.Shared.Containers; // Reserve edit: Trauma Xenobio
using Robust.Shared.Map; // Reserve edit: Trauma Xenobio
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Goobstation.Shared.Xenobiology.Systems;

// This handles slime breeding and mutation.
public partial class XenobiologySystem
{
    [Dependency] private MobGrowthSystem _growth = default!; // Reserve edit: Trauma Xenobio

    private List<Entity<SlimeComponent>> _splitting = new();

    private void InitializeBreeding()
    {
        SubscribeLocalEvent<PendingSlimeSpawnComponent, MapInitEvent>(OnPendingSlimeMapInit);
        SubscribeLocalEvent<PendingSlimeSpawnComponent, EntGotInsertedIntoContainerMessage>(OnPendingSlimeInserted); // Reserve edit: Trauma Xenobio
        SubscribeLocalEvent<SlimeComponent, MapInitEvent>(OnSlimeMapInit);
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
                _container.Insert(slime, args.Container);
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
        s.MaxOffspring += rand.Next(-1, 2);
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
        while (query.MoveNext(out var uid, out var slime, out var growthComp, out var hunger))
        {
            if (_timing.CurTime < slime.NextUpdateTime)
                continue;

            slime.NextUpdateTime = _timing.CurTime + _updateInterval;

            if (_mob.IsDead(uid)
                || growthComp.IsFirstStage) // W impossible to reuse shitcode larping as generic and reusable
                continue;

            var value = _hunger.GetHunger(hunger);
            if (value > slime.MitosisHunger - slime.JitterDifference)
                _jitter.DoJitter(uid, TimeSpan.FromSeconds(1), true);

            if (value < slime.MitosisHunger)
                continue;

            _splitting.Add((uid, slime));
        }

        foreach (var ent in _splitting)
        {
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
                Dirty(sl);
            }
        }

        _container.EmptyContainer(ent.Comp.Stomach);
        PredictedQueueDel(ent);
    }

    /// <summary>
    ///     Spawns a slime with a given mutation
    /// </summary>
    /// <param name="parent">The original entity.</param>
    /// <param name="newEntityProto">The proto of the entity being spawned.</param>
    /// <param name="selectedBreed">The selected breed of the entity.</param>
    private Entity<SlimeComponent>? SpawnSlime(EntityUid parent, [ForbidLiteral] EntProtoId newEntityProto, ProtoId<BreedPrototype> selectedBreed)
    {
        if (Deleted(parent) ||
            !ProtoMan.Resolve(selectedBreed, out var newBreed))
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
