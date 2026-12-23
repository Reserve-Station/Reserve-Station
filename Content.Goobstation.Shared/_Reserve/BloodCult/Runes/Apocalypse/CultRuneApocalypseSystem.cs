// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.DoAfter;
using Robust.Shared.Random;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Runes.Apocalypse;

public abstract partial class CultRuneApocalypseSystem : EntitySystem
{
    [Dependency] private SharedDoAfterSystem _doAfter = default!;

    [SubscribeLocalEvent]
    private void OnRuneInvoke(Entity<CultRuneApocalypseComponent> ent, ref RuneInvokeEvent args)
    {
        if (ent.Comp.Used || ent.Comp.Active)
            return;

        var doAfter = new DoAfterArgs(EntityManager, args.User, ent.Comp.InvokeTime, new ApocalypseRuneDoAfter(), ent, target: ent)
        {
            BreakOnMove = true
        };

        ent.Comp.Active = true;
        args.Handled = _doAfter.TryStartDoAfter(doAfter);
        if (!args.Handled)
            ent.Comp.Active = false;
        Dirty(ent);
    }
}

[Serializable, NetSerializable]
public sealed partial class ApocalypseRuneDoAfter : SimpleDoAfterEvent;
