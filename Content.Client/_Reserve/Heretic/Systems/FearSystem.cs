using Robust.Client.Graphics;
using System.Numerics;
using Content.Shared._Reserve.CCCVars;
using Content.Shared._Reserve.Heretic.Components.Side;
using Content.Shared._Reserve.Heretic.Systems.Side;
using Robust.Client.Audio;
using Robust.Client.Player;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Player;

namespace Content.Client._Reserve.Heretic.Systems;

public sealed partial class FearSystem : SharedFearSystem
{
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IOverlayManager _overlayMan = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private AudioSystem _audio = default!;

    private FearOverlay _overlay = default!;

    private float _volume = 1f;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<FearComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<FearComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<FearComponent, LocalPlayerAttachedEvent>(OnPlayerAttached);
        SubscribeLocalEvent<FearComponent, LocalPlayerDetachedEvent>(OnPlayerDetached);

        Subs.CVar(_cfg, CCCVars.SpecialAudioVolume, SetVolume, true);

        _overlay = new();
    }

    private void SetVolume(float volume)
    {
        _volume = volume;

        if (!TryComp(_player.LocalEntity, out FearComponent? fear))
            return;

        ResetSounds(fear);
    }

    protected override void UpdateSoundVolume(Entity<FearComponent> ent)
    {
        if (_player.LocalEntity != ent.Owner || ent.Comp.LifeStage > ComponentLifeStage.Running)
        {
            StopSounds(ent.Comp);
            return;
        }

        ResetSounds(ent.Comp);
    }

    private void ResetSounds(FearComponent fear)
    {
        var totalFear = fear.TotalFear;

        var fearVolume = GetSoundVolume(fear.FearVolumeCurve, totalFear);
        fear.FearAudio = PlaySound(fear.FearAudio, fear.FearSound, fearVolume);
        var horrorVolume = GetSoundVolume(fear.HorrorVolumeCurve, totalFear);
        fear.HorrorAudio = PlaySound(fear.HorrorAudio, fear.HorrorSound, horrorVolume);
    }

    private void OnPlayerAttached(Entity<FearComponent> ent, ref LocalPlayerAttachedEvent args)
    {
        _overlayMan.AddOverlay(_overlay);
    }

    private void OnPlayerDetached(Entity<FearComponent> ent, ref LocalPlayerDetachedEvent args)
    {
        StopSounds(ent.Comp);

        _overlayMan.RemoveOverlay(_overlay);
    }

    private void OnStartup(Entity<FearComponent> ent, ref ComponentStartup args)
    {
        if (_player.LocalEntity != ent.Owner)
            return;

        _overlayMan.AddOverlay(_overlay);
    }

    private void OnShutdown(Entity<FearComponent> ent, ref ComponentShutdown args)
    {
        StopSounds(ent.Comp);

        if (_player.LocalEntity != ent.Owner)
            return;

        _overlayMan.RemoveOverlay(_overlay);
    }

    private float? GetSoundVolume(List<Vector2> volumeCurve, float fear)
    {
        var minIdx = volumeCurve.FindLastIndex(x => x.X <= fear);
        if (minIdx == -1)
            return null;
        var maxIdx = volumeCurve.FindIndex(x => x.X >= fear);
        if (maxIdx == -1)
            return null;

        var min = volumeCurve[minIdx];
        var max = volumeCurve[maxIdx];
        return MathHelper.Lerp(min.Y, max.Y, InverseLerp(min.X, max.X, fear));
    }

    private Entity<AudioComponent>? PlaySound(Entity<AudioComponent>? audio, SoundSpecifier sound, float? volume)
    {
        if (_volume <= 0f || volume is not { } baseVol)
        {
            if (audio is { } aud && !TerminatingOrDeleted(aud))
                _audio.Stop(aud, aud.Comp);
            return null;
        }

        var vol = baseVol + SharedAudioSystem.GainToVolume(_volume);
        if (audio is { } existing && !TerminatingOrDeleted(existing))
        {
            _audio.SetVolume(existing, vol, existing.Comp);
            return existing;
        }

        return _audio.PlayGlobal(sound, Filter.Local(), false, AudioParams.Default.WithLoop(true).WithVolume(vol));
    }

    private float InverseLerp(float min, float max, float value)
    {
        return max <= min ? 1f : Math.Clamp((value - min) / (max - min), 0f, 1f);
    }

    // If FearComponent is deleted serverside without predicting deletion clientside, sounds keep playing for some
    // reason. This shouldn't really happen unless you delete the component via VV. At least detaching playing stops
    // sounds normally (I spent too much time trying to fix it)
    private void StopSounds(FearComponent fear)
    {
        if (fear.FearAudio is { } aud1 && !TerminatingOrDeleted(aud1))
            _audio.Stop(aud1, aud1.Comp);
        if (fear.HorrorAudio is { } aud2 && !TerminatingOrDeleted(aud2))
            _audio.Stop(aud2, aud2.Comp);
    }
}
