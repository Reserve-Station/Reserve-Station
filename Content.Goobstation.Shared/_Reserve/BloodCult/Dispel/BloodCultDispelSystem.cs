// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Dispel;

public sealed partial class BloodCultDispelSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private EntityQuery<RuneDrawerComponent> _drawerQuery = default!;

    [SubscribeLocalEvent]
    private void OnInteract(Entity<BloodCultDispelComponent> ent, ref InteractUsingEvent args)
    {
        var user = args.User;
        if (args.Handled || !_drawerQuery.HasComp(args.Used) || !_cult.IsCultist(user))
            return;

        if (_net.IsServer)
            _popup.PopupEntity(Loc.GetString(ent.Comp.Text), user, user);
        QueueDel(ent);
        args.Handled = true;
    }
}
