using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Curses;

[Serializable, NetSerializable, DataRecord]
public partial record struct CurseData(NetEntity Ent, string Name, float Multiplier, TimeSpan NextCurseTime);

[Serializable, NetSerializable]
public sealed class PickCurseVictimState(HashSet<CurseData> data) : BoundUserInterfaceState
{
    public HashSet<CurseData> Data = data;
}

[Serializable, NetSerializable]
public sealed class CurseSelectedMessage(NetEntity ent, EntProtoId curse) : BoundUserInterfaceMessage
{
    public NetEntity Victim = ent;

    public EntProtoId Curse = curse;
}

[Serializable, NetSerializable]
public enum HereticCurseUiKey : byte
{
    Key
}
