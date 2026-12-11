using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Components.Side;

/// <summary>
/// Empowers projectiles if aimed at the target, controlled by <see cref="AimedRifleComponent"/>
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class LionhunterRifleComponent : Component;
