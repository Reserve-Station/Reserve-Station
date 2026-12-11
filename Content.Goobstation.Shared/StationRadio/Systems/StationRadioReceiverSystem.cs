// SPDX-FileCopyrightText: 2026 Goob Station Contributors
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Shared.StationRadio.Components;
using Content.Goobstation.Shared.StationRadio.Events;
using Content.Shared._Reserve.Audio; // Reserve edit: Jukebox Volume
using Content.Shared.Interaction;
using Content.Shared.Power;
using Content.Shared.Power.EntitySystems;
using Robust.Shared.Audio.Systems;

namespace Content.Goobstation.Shared.StationRadio.Systems;

public sealed partial class StationRadioReceiverSystem : EntitySystem
{
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedPowerReceiverSystem _power = default!;
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<StationRadioReceiverComponent, StationRadioMediaPlayedEvent>(OnMediaPlayed);
        SubscribeLocalEvent<StationRadioReceiverComponent, StationRadioMediaStoppedEvent>(OnMediaStopped);
        SubscribeLocalEvent<StationRadioReceiverComponent, ActivateInWorldEvent>(OnRadioToggle);
        SubscribeLocalEvent<StationRadioReceiverComponent, PowerChangedEvent>(OnPowerChanged);
    }

    private void OnPowerChanged(EntityUid uid, StationRadioReceiverComponent comp, PowerChangedEvent args)
    {
        ClearStaleSound(comp);
        // Reserve edit: Jukebox Volume - SetGain was given dB
        if (comp.SoundEntity != null)
            _audio.SetVolume(comp.SoundEntity, args.Powered && comp.Active ? comp.DefaultParams.Volume : float.NegativeInfinity);
    }

    private void OnRadioToggle(EntityUid uid, StationRadioReceiverComponent comp, ActivateInWorldEvent args)
    {
        comp.Active = !comp.Active;
        ClearStaleSound(comp);
        if (comp.SoundEntity != null && _power.IsPowered(uid))
            _audio.SetVolume(comp.SoundEntity, comp.Active ? comp.DefaultParams.Volume : float.NegativeInfinity); // Reserve edit: Jukebox Volume
    }

    private void ClearStaleSound(StationRadioReceiverComponent comp)
    {
        if (comp.SoundEntity is { } sound && TerminatingOrDeleted(sound))
            comp.SoundEntity = null;
    }

    private void OnMediaPlayed(EntityUid uid, StationRadioReceiverComponent comp, StationRadioMediaPlayedEvent args)
    {
        var audio = _audio.PlayPredicted(args.MediaPlayed, uid, uid, comp.DefaultParams);
        // Reserve edit start: Jukebox Volume
        if (audio is not { } playing)
            return;

        comp.SoundEntity = playing.Entity;
        EnsureComp<ReserveJukeboxAudioComponent>(playing.Entity);
        if (!_power.IsPowered(uid) || !comp.Active)
            _audio.SetVolume(comp.SoundEntity, float.NegativeInfinity);
        // Reserve edit end: Jukebox Volume
    }

    private void OnMediaStopped(EntityUid uid, StationRadioReceiverComponent comp, StationRadioMediaStoppedEvent args)
    {
        ClearStaleSound(comp);
        if (comp.SoundEntity == null)
            return;

        comp.SoundEntity = _audio.Stop(comp.SoundEntity);
    }
}
