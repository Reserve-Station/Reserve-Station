using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Ui;

[Serializable, NetSerializable]
public sealed class HereticGhoulRecallUiState(List<GhoulRecallData> ghouls) : BoundUserInterfaceState
{
    public List<GhoulRecallData> Ghouls = ghouls;
}

[Serializable, NetSerializable, DataRecord]
public partial record struct GhoulRecallData(NetEntity Ent, string Name, float? Distance);

[Serializable, NetSerializable]
public sealed class HereticGhoulRecallMessage(NetEntity ghoul) : BoundUserInterfaceMessage
{
    public NetEntity Ghoul = ghoul;
}
