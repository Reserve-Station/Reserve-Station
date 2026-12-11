using Robust.Shared.Serialization;

namespace Content.Shared._Reserve.Camera;

/// <summary>
///     Categorizes screenshake commands so their intensity can be configured independently.
/// </summary>
[Serializable, NetSerializable]
public enum ESScreenshakeType : byte
{
    General = 0,
    Explosion = 1,
    Melee = 2,
}
