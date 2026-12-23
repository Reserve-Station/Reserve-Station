// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Shared._Reserve.Spider;
using Content.Server._Reserve.Animals;
using Content.Server.Popups;
using Content.Shared.Mobs.Systems;

namespace Content.Goobstation.Server._Reserve.Spider;

public sealed partial class MaintSpiderSystem : EntitySystem
{
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private PopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<MaintSpiderComponent, EggLayAttemptEvent>(OnEggLayAttempt);
    }

    private void OnEggLayAttempt(Entity<MaintSpiderComponent> ent, ref EggLayAttemptEvent args)
    {
        if (args.Cancelled)
            return;

        // Only runs when a spider tries to lay, so counting on demand is cheaper than tracking the population.
        var count = 0;
        var query = EntityQueryEnumerator<MaintSpiderComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            if (_mobState.IsDead(uid) || ++count < ent.Comp.MaxPopulation)
                continue;

            _popup.PopupEntity(Loc.GetString("maint-spider-population-cap"), ent, ent);
            args.Cancelled = true;
            return;
        }
    }
}
