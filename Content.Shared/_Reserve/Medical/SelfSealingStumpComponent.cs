using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.Medical;

/// <summary>
/// Часть тела, которая закрывает раны от ампутации без хирургического вмешательства.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class SelfSealingStumpComponent : Component;
