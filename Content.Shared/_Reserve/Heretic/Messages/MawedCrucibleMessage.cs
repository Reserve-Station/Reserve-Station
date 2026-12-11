using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Messages;

[Serializable, NetSerializable]
public sealed class MawedCrucibleMessage(EntProtoId proto) : BoundUserInterfaceMessage
{
    public readonly EntProtoId Proto = proto;
}

[Serializable, NetSerializable]
public enum MawedCrucibleUiKey : byte
{
    Key
}
