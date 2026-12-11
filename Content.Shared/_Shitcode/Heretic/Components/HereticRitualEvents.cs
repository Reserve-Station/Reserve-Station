// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Reserve.Heretic.Components.PathSpecific.Lock;
using Content.Shared.Heretic.Prototypes;
using Content.Shared.Polymorph;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Goobstation.Heretic.Components;

// Reserve start: entity-based ritual message and eldritch id UI
[Serializable, NetSerializable]
public sealed class HereticRitualMessage(NetEntity ritual) : BoundUserInterfaceMessage
{
    public NetEntity Ritual = ritual;
}
// Reserve end

[Serializable, NetSerializable]
public enum HereticRitualRuneUiKey : byte
{
    Key
}

[Serializable, NetSerializable]
public sealed class HereticShapeshiftMessage(ProtoId<PolymorphPrototype> protoId) : BoundUserInterfaceMessage
{
    public ProtoId<PolymorphPrototype> ProtoId = protoId;
}

[Serializable, NetSerializable]
public enum HereticShapeshiftUiKey : byte
{
    Key
}

// Reserve start: eldritch id UI message
[Serializable, NetSerializable]
public sealed class EldritchIdMessage(EldritchIdConfiguration config) : BoundUserInterfaceMessage
{
    public EldritchIdConfiguration Config = config;
}

[Serializable, NetSerializable]
public enum EldritchIdUiKey : byte
{
    Key
}
// Reserve end
