// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.EntityEffects;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Runes.Barrier;

public sealed partial class CultEffectRuneSystem : EntitySystem
{
    [Dependency] private SharedEntityEffectsSystem _effects = default!;

    [SubscribeLocalEvent]
    private void OnRuneInvoke(Entity<CultEffectRuneComponent> ent, ref RuneInvokeEvent args)
    {
        if (args.Handled)
            return;

        _effects.ApplyEffects(ent, ent.Comp.Effects, user: args.User);
        args.Handled = true;
    }
}
