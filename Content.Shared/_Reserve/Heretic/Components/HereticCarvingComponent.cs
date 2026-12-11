using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Components;

/// <summary>
/// Used for removing carvings and checking for duplicates on the same tile.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class HereticCarvingComponent : Component;
