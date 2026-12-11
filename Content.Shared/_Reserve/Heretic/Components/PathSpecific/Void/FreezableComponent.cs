using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Components.PathSpecific.Void;

/// <summary>
/// Added to walls which can be converted to ice walls by aristocrat's way.
/// Obviously should not be added to ice walls.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class FreezableWallComponent : Component;
