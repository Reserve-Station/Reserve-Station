// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Actions;
using Content.Shared.DoAfter;
using Content.Shared.Heretic.Prototypes;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Utility;

namespace Content.Shared._Goobstation.Heretic.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class CarvingKnifeComponent : Component
{
    [DataField]
    public List<EntProtoId> Carvings = new(); // Reserve: Trauma heretic

    [DataField(serverOnly: true)]
    public List<EntityUid> DrawnRunes = new();

    [DataField]
    public int MaxRuneAmount = 3;

    [DataField]
    public TimeSpan RuneDrawTime = TimeSpan.FromSeconds(1f); // Reserve: Trauma heretic

    [DataField]
    public SoundSpecifier Sound = new SoundPathSpecifier("/Audio/Items/sheath.ogg"); // Reserve: Trauma heretic

    [DataField]
    public EntProtoId RunebreakAction = "ActionRunebreak";

    [DataField]
    public EntityUid? RunebreakActionEntity;
}

[Serializable, NetSerializable]
public sealed class RuneCarvingSelectedMessage(EntProtoId protoId) : BoundUserInterfaceMessage // Reserve: Trauma heretic
{
    public EntProtoId ProtoId { get; } = protoId; // Reserve: Trauma heretic
}

[Serializable, NetSerializable]
public enum CarvingKnifeUiKey : byte
{
    Key
}

[Serializable, NetSerializable]
public sealed partial class CarveRuneDoAfterEvent : DoAfterEvent
{
    public EntProtoId Carving; // Reserve: Trauma heretic

    // Reserve start: Trauma heretic
    public CarveRuneDoAfterEvent() {}
    public CarveRuneDoAfterEvent(EntProtoId carving)
    // Reserve end
    {
        Carving = carving;
    }

    public override DoAfterEvent Clone() => new CarveRuneDoAfterEvent(Carving); // Reserve: Trauma heretic
}

public sealed partial class DeleteAllCarvingsEvent : InstantActionEvent;
