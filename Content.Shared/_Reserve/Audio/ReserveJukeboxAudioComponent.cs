using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.Audio;

/// <summary>
/// Marks a music stream controlled by the local jukebox volume setting.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class ReserveJukeboxAudioComponent : Component
{
    public const float PlaybackVolume = 3f;
}
