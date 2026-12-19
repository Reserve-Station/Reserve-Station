// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Actions;
using Content.Server.Animals.Components;
using Content.Server._Reserve.Animals; // Reserve edit: Maintenance spiders
using Content.Server.Popups;
using Content.Shared.Actions.Events;
using Content.Shared.Mobs.Systems;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;
using Content.Shared.Storage;
using Robust.Server.Audio;
using Robust.Shared.Player;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server.Animals.Systems;

/// <summary>
///     Gives the ability to lay eggs/other things;
///     produces endlessly if the owner does not have a HungerComponent.
/// </summary>
public sealed partial class EggLayerSystem : EntitySystem // Goob - Made Partial
{
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly ActionsSystem _actions = default!;
    [Dependency] private readonly AudioSystem _audio = default!;
    [Dependency] private readonly HungerSystem _hunger = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;

    private readonly List<Entity<EggLayerComponent>> _eligibleEggLayers = new(); // Reserve edit: Maintenance spiders

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<EggLayerComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<EggLayerComponent, EggLayInstantActionEvent>(OnEggLayAction);
        SubscribeLocalEvent<EggLayerComponent, ComponentShutdown>(OnShutdown); //_Trauma
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var query = EntityQueryEnumerator<EggLayerComponent>();
        _eligibleEggLayers.Clear(); // Goob - self-spawning // Reserve edit: Maintenance spiders
        while (query.MoveNext(out var uid, out var eggLayer))
        {
            // Reserve edit: Maintenance spiders - cheapest check first, so most layers skip the lookups below
            if (_timing.CurTime < eggLayer.NextGrowth)
                continue;

            // Goobstation - hard hunger requirement
            if (eggLayer.HungerRequired && !HasComp<HungerComponent>(uid))
                continue;

            // Players should be using the action.
            if (HasComp<ActorComponent>(uid))
                continue;

            // Randomize next growth time for more organic egglaying.
            eggLayer.NextGrowth += TimeSpan.FromSeconds(_random.NextFloat(eggLayer.EggLayCooldownMin, eggLayer.EggLayCooldownMax));

            if (_mobState.IsDead(uid))
                continue;

            // Hungerlevel check/modification is done in TryLayEgg()
            // so it's used for player controlled chickens as well.
            _eligibleEggLayers.Add((uid, eggLayer)); // Goob - self-spawning // Reserve edit: Maintenance spiders
        }
        // Goob - self-spawning start
        foreach (var ent in _eligibleEggLayers) // Reserve edit: Maintenance spiders
        {
            TryLayEgg(ent.Owner, ent.Comp);
        }
        // Goob - self-spawning end
    }

    private void OnMapInit(EntityUid uid, EggLayerComponent component, MapInitEvent args)
    {
        _actions.AddAction(uid, ref component.Action, component.EggLayAction);
        component.NextGrowth = _timing.CurTime + TimeSpan.FromSeconds(_random.NextFloat(component.EggLayCooldownMin, component.EggLayCooldownMax));
    }

    private void OnEggLayAction(EntityUid uid, EggLayerComponent egglayer, EggLayInstantActionEvent args)
    {
        // Cooldown is handeled by ActionAnimalLayEgg in types.yml.
        args.Handled = TryLayEgg(uid, egglayer);
    }

    public bool TryLayEgg(EntityUid uid, EggLayerComponent? egglayer)
    {
        if (!Resolve(uid, ref egglayer))
            return false;

        if (_mobState.IsDead(uid))
            return false;

        // Reserve edit start: Maintenance spiders
        var attempt = new EggLayAttemptEvent();
        RaiseLocalEvent(uid, ref attempt);
        if (attempt.Cancelled)
            return false;
        // Reserve edit end: Maintenance spiders

        // Goobstation - hard hunger requirement
        if (egglayer.HungerRequired && !HasComp<HungerComponent>(uid))
        {
            _popup.PopupEntity(Loc.GetString("action-popup-lay-egg-unable"), uid, uid);
            return false;
        }

        // Allow infinitely laying eggs if they can't get hungry.
        if (TryComp<HungerComponent>(uid, out var hunger))
        {
            if (_hunger.GetHunger(hunger) < egglayer.HungerUsage)
            {
                _popup.PopupEntity(Loc.GetString(egglayer.TooHungryPopup), uid, uid); // Reserve edit: Mouse multiply popup
                return false;
            }

            _hunger.ModifyHunger(uid, -egglayer.HungerUsage, hunger);
        }

        foreach (var ent in EntitySpawnCollection.GetSpawns(egglayer.EggSpawn, _random))
        {
            SpawnNextToOrDrop(ent, uid); // goob edit
        }

        // Sound + popups
        _audio.PlayPvs(egglayer.EggLaySound, uid);
        _popup.PopupEntity(Loc.GetString(egglayer.LayPopupUser), uid, uid); // Reserve edit: Mouse multiply popup
        _popup.PopupEntity(Loc.GetString(egglayer.LayPopupOthers, ("entity", uid)), uid, Filter.PvsExcept(uid), true); // Reserve edit: Mouse multiply popup

        return true;
    }

//_Trauma
// Removes egg laying action when EggLayerComponent is removed from an entity.
     void OnShutdown(Entity<EggLayerComponent> ent, ref ComponentShutdown args)
    {
        _actions.RemoveAction(ent.Comp.Action);
    }
}
