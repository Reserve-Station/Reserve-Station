// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Reserve.Heretic.Systems;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared.StatusIcon.Components;
using Robust.Client.Player;

namespace Content.Client._Shitcode.Heretic;

// Reserve start: inherit SharedGhoulSystem and check MinionId
public sealed partial class GhoulSystem : SharedGhoulSystem
{
    [Dependency] private readonly IPlayerManager _player = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<GetStatusIconsEvent>(OnGetIcons);
    }

    private void OnGetIcons(ref GetStatusIconsEvent args)
    {
        if (_player.LocalEntity is not { } player)
            return;

        if (TryComp(player, out HereticMinionComponent? minion))
        {
            if (minion.BoundHeretic == args.Uid)
                args.StatusIcons.Add(ProtoMan.Index(minion.MasterIcon));

            if (TryComp(args.Uid, out HereticMinionComponent? minion2) && minion2.MinionId == minion.MinionId)
                args.StatusIcons.Add(ProtoMan.Index(minion.GhoulIcon));
        }
        else if (TryComp(args.Uid, out HereticMinionComponent? minion2) && minion2.BoundHeretic == player)
            args.StatusIcons.Add(ProtoMan.Index(minion2.GhoulIcon));
    }
}
// Reserve end
