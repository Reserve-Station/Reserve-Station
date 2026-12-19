using Content.Shared.Actions;
using Content.Shared.DoAfter;
using Content.Shared.FixedPoint;
using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._Reserve.Borer;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ReserveBorerComponent : Component
{
    [AutoNetworkedField] public int Points;
    [AutoNetworkedField] public bool Infested;
    [AutoNetworkedField] public bool Controlling;
}

public sealed partial class BorerInfestActionEvent : EntityTargetActionEvent;
public sealed partial class BorerStunActionEvent : EntityTargetActionEvent;
public sealed partial class BorerLeaveActionEvent : InstantActionEvent;
public sealed partial class BorerSpeakActionEvent : InstantActionEvent;
public sealed partial class BorerInjectMenuActionEvent : InstantActionEvent;
public sealed partial class BorerScanActionEvent : InstantActionEvent;
public sealed partial class BorerTakeActionEvent : InstantActionEvent;
public sealed partial class BorerReleaseActionEvent : InstantActionEvent;
public sealed partial class BorerReproduceActionEvent : InstantActionEvent;
public sealed partial class BorerResistActionEvent : InstantActionEvent;

[Serializable, NetSerializable]
public sealed partial class BorerInfestDoAfterEvent : SimpleDoAfterEvent;
[Serializable, NetSerializable]
public sealed partial class BorerTakeDoAfterEvent : SimpleDoAfterEvent;
[Serializable, NetSerializable]
public sealed partial class BorerResistDoAfterEvent : SimpleDoAfterEvent;
[Serializable, NetSerializable]
public sealed partial class BorerReproduceDoAfterEvent : SimpleDoAfterEvent;

[Serializable, NetSerializable]
public enum BorerUiKey : byte { Key }

[Serializable, NetSerializable]
public sealed class BorerUiState(bool scan, int points, Dictionary<string, int> reagents,
    Dictionary<string, FixedPoint2> blood) : BoundUserInterfaceState
{
    public readonly bool Scan = scan;
    public readonly int Points = points;
    public readonly Dictionary<string, int> Reagents = reagents;
    public readonly Dictionary<string, FixedPoint2> Blood = blood;
}

[Serializable, NetSerializable]
public sealed class BorerInjectMessage(string reagent) : BoundUserInterfaceMessage
{
    public readonly string Reagent = reagent;
}
