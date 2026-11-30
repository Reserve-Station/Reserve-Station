// SPDX-FileCopyrightText: 2025 LuciferEOS <stepanteliatnik2022@gmail.com>
// SPDX-FileCopyrightText: 2025 ReserveBot <211949879+ReserveBot@users.noreply.github.com>
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Shared._Slon.Spider;
using Content.Server.Popups;
using Content.Shared.DoAfter;
using Content.Shared.Maps;
using Content.Shared.Spider;

namespace Content.Goobstation.Server._Slon.Spider;

public sealed partial class WebPassageActionSystem : SharedWebPassageActionSystem
{
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private PopupSystem _popup = default!;
    [Dependency] private TurfSystem _turf = default!;

    private readonly HashSet<EntityUid> _tileEntities = [];

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WebPassageActionComponent, WebPassageActionEvent>(OnAction);
        SubscribeLocalEvent<WebPassageActionComponent, WebPassageDoAfterEvent>(OnDoAfter);
    }

    private void OnAction(Entity<WebPassageActionComponent> ent, ref WebPassageActionEvent args)
    {
        if (args.Handled || !CanPlaceWeb(ent))
            return;

        var doAfterArgs = new DoAfterArgs(EntityManager, ent, TimeSpan.FromSeconds(ent.Comp.DoAfter), new WebPassageDoAfterEvent(), ent)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
        };

        args.Handled = _doAfter.TryStartDoAfter(doAfterArgs);
    }

    private void OnDoAfter(Entity<WebPassageActionComponent> ent, ref WebPassageDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || !CanPlaceWeb(ent))
            return;

        SpawnAtPosition(ent.Comp.SpawnId, Transform(ent).Coordinates);
        args.Handled = true;
    }

    /// <summary>
    /// Webs can only be woven on a grid tile (not from inside vents or containers), one per tile.
    /// </summary>
    private bool CanPlaceWeb(EntityUid uid)
    {
        var xform = Transform(uid);
        if (xform.GridUid == null || xform.ParentUid != xform.GridUid)
        {
            _popup.PopupEntity(Loc.GetString("spider-web-action-nogrid"), uid, uid);
            return false;
        }

        _tileEntities.Clear();
        _turf.GetEntitiesInTile(xform.Coordinates, _tileEntities);
        foreach (var entity in _tileEntities)
        {
            if (!HasComp<SpiderWebObjectComponent>(entity))
                continue;

            _popup.PopupEntity(Loc.GetString("web-passage-action-blocked"), uid, uid);
            return false;
        }

        return true;
    }
}
