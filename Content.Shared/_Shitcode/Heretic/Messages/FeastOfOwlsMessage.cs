using Content.Shared.Eui;
using Robust.Shared.Serialization;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared.Heretic.Messages;

[Serializable, NetSerializable]
public sealed class FeastOfOwlsMessage(bool accepted) : BoundUserInterfaceMessage // Reserve: Trauma heretic
{
    public readonly bool Accepted = accepted;
}
// Reserve start: Trauma heretic

[Serializable, NetSerializable]
public enum FeastOfOwlsUiKey : byte
{
    Key
}
// Reserve end
