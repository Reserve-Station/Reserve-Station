using Content.Client._Reserve.Audio;
using Content.Goobstation.Shared.StationRadio.Components;
using Content.Goobstation.Shared.StationRadio.Events;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server.Power.Components;
using Content.Shared._Reserve.Audio;
using Content.Shared._Reserve.CCCVars;
using Content.Shared.Audio.Jukebox;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Audio;

public sealed class ReserveJukeboxVolumeTest : InteractionTest
{
    [TestCase("Jukebox")]
    [TestCase("HandledBoomBox")]
    public async Task JukeboxVolumeReplicates(string prototype)
    {
        var jukebox = await SpawnEntity(prototype, SEntMan.GetCoordinates(TargetCoords));
        await Server.WaitPost(() =>
        {
            if (SEntMan.TryGetComponent<ApcPowerReceiverComponent>(jukebox, out var power))
                power.NeedsPower = false;
        });
        await RunTicks(10);

        EntityUid stream = default;
        EntityUid other = default;
        await Server.WaitAssertion(() =>
        {
            SEntMan.EventBus.RaiseLocalEvent(jukebox, new JukeboxSelectedMessage("requiem"));
            SEntMan.EventBus.RaiseLocalEvent(jukebox, new JukeboxPlayingMessage());
            var component = SEntMan.GetComponent<JukeboxComponent>(jukebox);
            Assert.That(component.AudioStream, Is.Not.Null);
            stream = component.AudioStream!.Value;
            Assert.That(SEntMan.HasComponent<ReserveJukeboxAudioComponent>(stream), Is.True);
            Assert.That(SEntMan.GetComponent<AudioComponent>(stream).Params.Volume,
                Is.EqualTo(ReserveJukeboxAudioComponent.PlaybackVolume));

            var track = Server.ResolveDependency<IPrototypeManager>().Index<JukeboxPrototype>("requiem");
            var playing = Server.System<SharedAudioSystem>().PlayPvs(track.Path, jukebox, AudioParams.Default);
            Assert.That(playing, Is.Not.Null);
            other = playing!.Value.Entity;
            Assert.That(SEntMan.HasComponent<ReserveJukeboxAudioComponent>(other), Is.False);
        });
        await RunTicks(15);

        var cfg = Client.ResolveDependency<IConfigurationManager>();
        var volumeSystem = Client.System<ReserveJukeboxVolumeSystem>();
        var cStream = ToClient(SEntMan.GetNetEntity(stream));
        var cOther = ToClient(SEntMan.GetNetEntity(other));
        var original = cfg.GetCVar(ReserveAudioCVars.JukeboxVolume);
        try
        {
            await Client.WaitAssertion(() =>
            {
                Assert.That(CEntMan.HasComponent<ReserveJukeboxAudioComponent>(cStream), Is.True);
                Assert.That(CEntMan.HasComponent<ReserveJukeboxAudioComponent>(cOther), Is.False);
                var music = CEntMan.GetComponent<AudioComponent>(cStream);
                var unrelated = CEntMan.GetComponent<AudioComponent>(cOther);
                var baseline = music.Params.Volume;
                var baseGain = SharedAudioSystem.VolumeToGain(baseline);

                // Headless audio does not render real sound. Simulate an audible
                // source after the engine's distance/occlusion update.
                foreach (var gain in new[] { 1f, 0.5f, 0f, 0.25f, 1f })
                {
                    cfg.SetCVar(ReserveAudioCVars.JukeboxVolume, gain);
                    music.Gain = baseGain;
                    unrelated.Gain = 1f;
                    volumeSystem.FrameUpdate(0f);
                    Assert.That(music.Gain, Is.EqualTo(baseGain * gain).Within(0.001f));
                    Assert.That(music.Params.Volume, Is.EqualTo(baseline));
                    Assert.That(unrelated.Gain, Is.EqualTo(1f));
                }
                music.Gain = 0f;
                volumeSystem.FrameUpdate(0f);
                Assert.That(music.Gain, Is.Zero, "A source muted by distance stays muted.");
            });

            await Server.WaitPost(() =>
            {
                Server.System<SharedAudioSystem>().SetVolume(stream, -9f);
                SEntMan.EventBus.RaiseLocalEvent(jukebox, new JukeboxPauseMessage());
            });
            await RunTicks(15);
            await Server.WaitPost(() => SEntMan.EventBus.RaiseLocalEvent(jukebox, new JukeboxPlayingMessage()));
            await RunTicks(15);
            await Client.WaitAssertion(() =>
            {
                var music = CEntMan.GetComponent<AudioComponent>(cStream);
                Assert.That(music.Params.Volume, Is.EqualTo(-9f));
                Assert.That(music.State, Is.EqualTo(AudioState.Playing));
                cfg.SetCVar(ReserveAudioCVars.JukeboxVolume, 0.5f);
                music.Gain = SharedAudioSystem.VolumeToGain(-9f);
                volumeSystem.FrameUpdate(0f);
                Assert.That(music.Gain, Is.EqualTo(SharedAudioSystem.VolumeToGain(-9f) * 0.5f).Within(0.001f));
                Assert.That(music.Params.Volume, Is.EqualTo(-9f));
                Client.System<SharedAudioSystem>().SetGain(cStream, 0f);
                cfg.SetCVar(ReserveAudioCVars.JukeboxVolume, 1f);
                volumeSystem.FrameUpdate(0f);
                Assert.That(float.IsNegativeInfinity(music.Params.Volume), Is.True);
                Assert.That(music.Gain, Is.Zero);
            });
        }
        finally
        {
            await Client.WaitPost(() => cfg.SetCVar(ReserveAudioCVars.JukeboxVolume, original));
        }
    }

    [Test]
    public async Task MidiSliderSupports200Percent()
    {
        await Client.WaitAssertion(() =>
        {
            var cfg = Client.ResolveDependency<IConfigurationManager>();
            var original = cfg.GetCVar(Robust.Shared.CVars.MidiVolume);
            try
            {
                cfg.SetCVar(Robust.Shared.CVars.MidiVolume, 0.5f);
                var tab = new Content.Client.Options.UI.Tabs.AudioTab();
                var midi = tab.FindControl<Content.Client.Options.UI.OptionSlider>("SliderVolumeMidi");
                Assert.That(midi.Slider.MaxValue, Is.EqualTo(2f));
                Assert.That(midi.Slider.Value, Is.EqualTo(1f).Within(0.001f));
                cfg.SetCVar(Robust.Shared.CVars.MidiVolume, 1f);
                tab.Control.Initialize();
                Assert.That(midi.Slider.Value, Is.EqualTo(2f).Within(0.001f));
                cfg.SetCVar(Robust.Shared.CVars.MidiVolume, 0f);
                tab.Control.Initialize();
                Assert.That(midi.Slider.Value, Is.Zero);
            }
            finally
            {
                cfg.SetCVar(Robust.Shared.CVars.MidiVolume, original);
            }
        });
    }

    [Test]
    public async Task VinylAndRadioUseTheMusicVolume()
    {
        var coords = SEntMan.GetCoordinates(TargetCoords);
        var vinyl = await SpawnEntity("VinylPlayer", coords);
        var disk = await SpawnEntity("VinylDiskAI", coords);
        var radio = await SpawnEntity("StationRadioReceiver", coords);
        await Server.WaitPost(() =>
        {
            SEntMan.GetComponent<ApcPowerReceiverComponent>(vinyl).NeedsPower = false;
            SEntMan.GetComponent<ApcPowerReceiverComponent>(radio).NeedsPower = false;
        });
        await RunTicks(10);
        await Server.WaitAssertion(() =>
        {
            var containers = Server.System<SharedContainerSystem>();
            Assert.That(containers.TryGetContainer(vinyl, "vinyl", out var slot), Is.True);
            Assert.That(containers.Insert(disk, slot!), Is.True);
            var vinylStream = SEntMan.GetComponent<VinylPlayerComponent>(vinyl).SoundEntity;
            Assert.That(vinylStream, Is.Not.Null);

            var song = SEntMan.GetComponent<VinylComponent>(disk).Song;
            Assert.That(song, Is.Not.Null);
            SEntMan.EventBus.RaiseLocalEvent(radio, new StationRadioMediaPlayedEvent(song!));
            var radioStream = SEntMan.GetComponent<StationRadioReceiverComponent>(radio).SoundEntity;
            Assert.That(radioStream, Is.Not.Null);
            foreach (var stream in new[] { vinylStream!.Value, radioStream!.Value })
            {
                Assert.That(SEntMan.HasComponent<ReserveJukeboxAudioComponent>(stream), Is.True);
                Assert.That(SEntMan.GetComponent<AudioComponent>(stream).Params.Volume,
                    Is.EqualTo(ReserveJukeboxAudioComponent.PlaybackVolume));
            }
        });
    }
}
