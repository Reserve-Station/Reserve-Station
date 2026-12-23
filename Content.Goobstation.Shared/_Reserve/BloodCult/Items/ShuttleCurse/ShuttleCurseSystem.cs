// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Items;

public abstract partial class ShuttleCurseSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] protected SharedPopupSystem Popup = default!;

    [SubscribeLocalEvent]
    private void OnActivate(Entity<ShuttleCurseComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;

        var user = args.User;
        if (_cult.GetRule(user) is not { } rule)
        {
            if (_net.IsServer)
                Popup.PopupEntity(Loc.GetString("shuttle-curse-cant-activate"), ent, user, PopupType.MediumCaution);
            return;
        }

        if (rule.Comp.ShuttleDelays <= 0)
        {
            if (_net.IsServer)
                Popup.PopupEntity(Loc.GetString("shuttle-curse-max-charges"), ent, user, PopupType.MediumCaution);
            return;
        }

        DelayShuttle(ent, rule, user);
    }

    protected virtual void DelayShuttle(Entity<ShuttleCurseComponent> ent, Entity<BloodCultRuleComponent> rule, EntityUid user)
    {
        // emergency shuttle / round end cant be predicted :(
    }
}
