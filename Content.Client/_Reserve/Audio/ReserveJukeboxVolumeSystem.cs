using Content.Shared._Reserve.Audio;
using Content.Shared._Reserve.CCCVars;
using Robust.Client.Audio;
using Robust.Shared.Audio.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;

namespace Content.Client._Reserve.Audio;

public sealed class ReserveJukeboxVolumeSystem : EntitySystem
{
    [Dependency] private readonly IConfigurationManager _cfg = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;

    private float _volume = ReserveJukeboxAudioComponent.PlaybackVolume;

    public override void Initialize()
    {
        base.Initialize();
        UpdatesBefore.Add(typeof(AudioSystem));
        Subs.CVar(_cfg, ReserveAudioCVars.JukeboxVolume, OnVolumeChanged, true);
    }

    private void OnVolumeChanged(float value)
    {
        var gain = float.IsFinite(value) ? Math.Clamp(value, 0f, 1f) : 1f;
        _volume = ReserveJukeboxAudioComponent.PlaybackVolume + SharedAudioSystem.GainToVolume(gain);
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        // Применяем настройку только к музыкальным потокам.
        // Повторная проверка также учитывает новые потоки и обновления состояния с сервера.
        var query = AllEntityQuery<ReserveJukeboxAudioComponent, AudioComponent>();
        while (query.MoveNext(out var uid, out _, out var audio))
        {
            if (audio.Params.Volume == _volume)
                continue;

            // Движок сам управляет слышимостью по расстоянию и карте.
            // Не включаем заглушённый им источник до следующего обновления звука.
            var silent = audio.Gain == 0f;
            _audio.SetVolume(uid, _volume, audio);
            if (silent)
                audio.Gain = 0f;
        }
    }
}
