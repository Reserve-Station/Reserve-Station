// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Shared._Reserve.Spider;
using Content.Server.Popups;
using Content.Shared.DoAfter;
using Content.Shared.Spider;
using Robust.Shared.Map.Components;

namespace Content.Goobstation.Server._Reserve.Spider;

public sealed partial class WebPassageActionSystem : EntitySystem
{
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private PopupSystem _popup = default!;
    [Dependency] private SharedMapSystem _map = default!;

    private EntityQuery<SpiderWebObjectComponent> _webQuery;

    public override void Initialize()
    {
        base.Initialize();

        _webQuery = GetEntityQuery<SpiderWebObjectComponent>();

        SubscribeLocalEvent<WebPassageActionComponent, WebPassageActionEvent>(OnAction);
        SubscribeLocalEvent<WebPassageActionComponent, WebPassageDoAfterEvent>(OnDoAfter);
    }

    private void OnAction(Entity<WebPassageActionComponent> ent, ref WebPassageActionEvent args)
    {
        if (args.Handled || !CanPlaceWeb(ent))
            return;

        var doAfterArgs = new DoAfterArgs(EntityManager, ent, ent.Comp.DoAfter, new WebPassageDoAfterEvent(), ent)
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
        if (xform.GridUid is not { } gridUid
            || xform.ParentUid != gridUid
            || !TryComp<MapGridComponent>(gridUid, out var grid))
        {
            _popup.PopupEntity(Loc.GetString("spider-web-action-nogrid"), uid, uid);
            return false;
        }

        var tile = _map.TileIndicesFor(gridUid, grid, xform.Coordinates);
        var anchored = _map.GetAnchoredEntities((gridUid, grid), tile);
        while (anchored.MoveNext(out var entity))
        {
            if (!_webQuery.HasComp(entity.Value))
                continue;

            _popup.PopupEntity(Loc.GetString("web-passage-action-blocked"), uid, uid);
            return false;
        }

        return true;
    }
}
