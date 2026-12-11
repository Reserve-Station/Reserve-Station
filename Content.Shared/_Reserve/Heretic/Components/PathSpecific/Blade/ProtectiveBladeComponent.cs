using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Components.PathSpecific.Blade;

/// <summary>
///     Indicates that an entity can act as a protective blade.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ProtectiveBladeComponent : Component
{
    [DataField, AutoNetworkedField]
    public EntityUid User;
}
