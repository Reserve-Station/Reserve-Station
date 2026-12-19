// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.EntityEffects;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Melee.Events;
using Content.Goobstation.Shared._Reserve.BloodCult.Items;
using Robust.Shared.Timing;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Spells;

public sealed partial class BloodCultTeleportSpellSystem : EntitySystem
{
    [Dependency] private SharedEntityEffectsSystem _effects = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private EntityQuery<CultItemComponent> _cultItemQuery = default!;

    [SubscribeLocalEvent]
    private void OnMeleeHit(EntityUid uid, BloodCultCombatMarkComponent comp, AttackedEvent args)
    {
        // The server owns the mark's deadline; the cleanup pass may not have run yet.
        if (comp.Consumed || (!_net.IsClient && _timing.CurTime >= comp.DisappearTime) ||
            !_cultItemQuery.HasComp(args.Used) || !_cult.IsCultist(args.User))
            return;

        comp.Consumed = true;
        _effects.TryApplyEffect(uid, comp.Effect, user: args.User);
        RemCompDeferred(uid, comp);
    }

    [SubscribeLocalEvent]
    private void OnStunned(Entity<BloodCultCombatMarkComponent> ent, ref StunnedEvent args)
    {
        // Another hit can arrive before deferred removal at the end of the tick.
        ent.Comp.Consumed = true;
        RemCompDeferred(ent, ent.Comp);
    }

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<BloodCultCombatMarkComponent> ent, ref MapInitEvent args)
    {
        ent.Comp.DisappearTime = _timing.CurTime + ent.Comp.Duration;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_net.IsClient)
            return;

        var now = _timing.CurTime;

        var query = EntityQueryEnumerator<BloodCultCombatMarkComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (now < comp.DisappearTime)
                continue;

            RemCompDeferred(uid, comp);
        }
    }
}
