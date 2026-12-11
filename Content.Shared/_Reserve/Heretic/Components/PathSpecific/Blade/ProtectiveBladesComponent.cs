using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Components.PathSpecific.Blade;

/// <summary>
/// Whether this entity has orbiting blades
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ProtectiveBladesComponent : Component
{
    [DataField, AutoNetworkedField]
    public List<EntityUid> Blades = new();

    [DataField]
    public float ProjectileSpeed = 6.5f;

    [DataField]
    public EntProtoId BlockShootStatus = "BlockProtectiveBladeShootStatusEffect";

    [DataField]
    public TimeSpan BladeShootDelay = TimeSpan.FromMilliseconds(250);
}
