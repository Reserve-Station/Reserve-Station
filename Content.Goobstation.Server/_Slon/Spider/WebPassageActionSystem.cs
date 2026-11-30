// SPDX-FileCopyrightText: 2025 LuciferEOS <stepanteliatnik2022@gmail.com>
// SPDX-FileCopyrightText: 2025 ReserveBot <211949879+ReserveBot@users.noreply.github.com>
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Shared._Slon.Spider;
using Content.Server.DoAfter;
using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Goobstation.Server._Slon.Spider;

public sealed partial class WebPassageActionSystem : SharedWebPassageActionSystem
{
    [Dependency] private DoAfterSystem _doAfter = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WebPassageActionComponent, WebPassageActionEvent>(OnAction);
        SubscribeLocalEvent<WebPassageActionComponent, WebPassageDoAfterEvent>(OnDoAfter);
    }

    private void OnAction(EntityUid uid, WebPassageActionComponent comp, WebPassageActionEvent args)
    {
        var ev = new WebPassageDoAfterEvent();
        var doAfterArgs = new DoAfterArgs(EntityManager, uid, TimeSpan.FromSeconds(comp.DoAfter), ev, uid)
        {
            BreakOnMove = true,
            BreakOnDamage = true
        };

        _doAfter.TryStartDoAfter(doAfterArgs);
    }

    private void OnDoAfter(EntityUid uid, WebPassageActionComponent comp, WebPassageDoAfterEvent ev)
    {
        if (ev.Cancelled
            || ev.Handled)
            return;

        var coords = Transform(uid).Coordinates;
        EntityManager.SpawnEntity(comp.SpawnId, coords);
        ev.Handled = true;
    }

}
