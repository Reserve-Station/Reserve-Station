using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared._Shitcode.Heretic.Systems;
using Content.Shared._Reserve.Heretic.Systems;
using Content.Shared._Reserve.Heretic.Systems.PathSpecific.Ash;

namespace Content.Shared._Reserve.Heretic.Components.PathSpecific.Ash;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CrackedLanternComponent : Component
{
    [DataField, AutoNetworkedField]
    public EntityUid? Summoned;

    [DataField]
    public EntProtoId<CrackedLanternSummonComponent> SummonProto = "LanternHereticSummon";
}
