using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.Audio;

/// <summary>
/// Отмечает музыкальный поток аппарата, а не все звуки предмета.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class ReserveJukeboxAudioComponent : Component
{
    public const float PlaybackVolume = -6f;
}
