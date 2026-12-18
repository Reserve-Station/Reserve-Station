using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.Medical;

/// <summary>
/// A self-sealing limb that doesn't need surgery to get sealed.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class SelfSealingStumpComponent : Component;
