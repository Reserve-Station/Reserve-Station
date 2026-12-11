using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared._Reserve.Waypointer.Components;

namespace Content.Shared._Reserve.Heretic.Components;

/// <summary>
/// "Clientside" version of <see cref="ActiveWaypointerComponent"/>
/// Server doesn't change this in any way but waypointer overlay still process it
/// Useful when you don't need any actions or pvs overrides
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class SimpleWaypointerComponent : ActiveWaypointerComponent;
