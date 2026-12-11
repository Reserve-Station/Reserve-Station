using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Damage;

namespace Content.Shared._Reserve.Heretic.Components.Ghoul;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class FleshHereticMindComponent : Component
{
    [DataField, AutoNetworkedField]
    public List<EntityUid> Ghouls = new();

    [DataField, AutoNetworkedField]
    public int GhoulLimit = 3;

    [DataField, AutoNetworkedField]
    public DamageSpecifier WormSustainedDamage = new();
}

[Serializable, NetSerializable]
public enum HereticGhoulRecallKey : byte
{
    Key
}
