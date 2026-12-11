using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.Heretic.Components;

/// <summary>
/// Component added to entities without a mind, previous mind of which was a heretic.
/// Used for heretic-heretic sacrifices.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class HereticBodyComponent : Component
{
    [DataField]
    public EntityUid? Mind;
}
