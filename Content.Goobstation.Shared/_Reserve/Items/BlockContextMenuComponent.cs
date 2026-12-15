using Content.Shared.Whitelist;
using Robust.Shared.GameStates;

namespace Content.Goobstation.Shared._Reserve.Items;

[RegisterComponent, NetworkedComponent]
public sealed partial class BlockContextMenuComponent : Component
{
    [DataField] public EntityWhitelist? Whitelist;
    [DataField] public EntityWhitelist? Blacklist;
}
