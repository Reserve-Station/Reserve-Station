using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._Reserve.Antags.Vampires.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class VampiricRuneVisualsComponent : Component
{
}

[Serializable, NetSerializable]
public enum VampiricRuneVisuals : byte
{
    Color
}
