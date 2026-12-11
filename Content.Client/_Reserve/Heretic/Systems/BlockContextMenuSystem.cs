using Content.Shared.Whitelist;
using Content.Goobstation.Common.Heretic;
using Content.Shared._Reserve.Heretic.Components;

namespace Content.Client._Reserve.Heretic.Systems;

public sealed partial class BlockContextMenuSystem : EntitySystem
{
    [Dependency] private EntityWhitelistSystem _whitelist = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BlockContextMenuComponent, ShouldBlockContextMenuEvent>(OnShouldBlock);
    }

    private void OnShouldBlock(Entity<BlockContextMenuComponent> ent, ref ShouldBlockContextMenuEvent args)
    {
        if (_whitelist.CheckBoth(args.Target, ent.Comp.Blacklist, ent.Comp.Whitelist))
            args.ShouldBlock = true;
    }
}
