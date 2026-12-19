// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Common.Interactions;
using Content.Shared.Whitelist;

namespace Content.Goobstation.Shared._Reserve.Items;

public sealed partial class UseWhitelistSystem : EntitySystem
{
    [Dependency] private EntityWhitelistSystem _whitelist = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<UseWhitelistComponent, UseInHandAttemptEvent>(OnUseAttempt);
    }

    private void OnUseAttempt(EntityUid uid, UseWhitelistComponent component, UseInHandAttemptEvent args)
    {
        var user = args.User;
        if (args.Cancelled || _whitelist.IsWhitelistPass(component.Whitelist, user))
            return;

        args.Cancel();
    }
}
