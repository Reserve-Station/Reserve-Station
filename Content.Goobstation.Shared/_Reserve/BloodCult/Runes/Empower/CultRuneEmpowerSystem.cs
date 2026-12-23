// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Goobstation.Shared._Reserve.BloodCult.Empower;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Runes.Empower;

public sealed partial class CultRuneEmpowerSystem : EntitySystem
{
    [SubscribeLocalEvent]
    private void OnRuneInvoke(Entity<CultRuneEmpowerComponent> ent, ref RuneInvokeEvent args)
    {
        // TODO: make it use compregistry to be more generic
        var user = args.User;
        if (HasComp<BloodCultEmpoweredComponent>(user))
        {
            args.Popup = Loc.GetString("cult-rune-already-empowered");
            return;
        }

        EnsureComp<BloodCultEmpoweredComponent>(user);
        args.Handled = true;
    }
}
