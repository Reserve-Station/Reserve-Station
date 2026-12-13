using Content.Shared._Reserve.Audio;
using Content.Shared.CCVar;
using Robust.Client.Audio;
using Robust.Shared.Audio.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;

namespace Content.Client._Reserve.Audio;

public sealed class ReserveJukeboxVolumeSystem : EntitySystem
{
    [Dependency] private readonly IConfigurationManager _cfg = default!;

    private float _gain = 1f;

    public override void Initialize()
    {
        base.Initialize();
        UpdatesAfter.Add(typeof(AudioSystem));
        Subs.CVar(_cfg, CCVars.JukeboxVolume, OnVolumeChanged, true);
    }

    private void OnVolumeChanged(float value)
    {
        _gain = float.IsFinite(value) ? Math.Clamp(value, 0f, 1f) : 1f;
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        if (_gain >= 1f)
            return;

        var query = AllEntityQuery<ReserveJukeboxAudioComponent, AudioComponent>();
        while (query.MoveNext(out _, out var audio))
        {
            // Preserve distance and map muting.
            var gain = audio.Gain;
            if (gain == 0f)
                continue;

            // Preserve server-authored AudioParams.
            var target = SharedAudioSystem.VolumeToGain(audio.Params.Volume) * _gain;
            if (target == 0f || MathF.Abs(gain - target) > 0.0001f)
                audio.Gain = target;
        }
    }
}
