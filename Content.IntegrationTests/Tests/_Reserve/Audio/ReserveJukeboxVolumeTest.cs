using Content.Client._Reserve.Audio;
using Content.Shared._Reserve.Audio;
using Content.Shared._Reserve.CCCVars;
using Content.Shared.Audio.Jukebox;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Audio;

[TestFixture]
public sealed class ReserveJukeboxVolumeTest
{
    [Test]
    public async Task JukeboxMarksOnlyMusic()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var entities = server.EntMan;
            // Переносной аппарат без питания использует тот же серверный JukeboxSystem.
            var jukebox = entities.SpawnEntity(null, map.GridCoords);
            entities.EnsureComponent<AppearanceComponent>(jukebox);
            var component = entities.EnsureComponent<JukeboxComponent>(jukebox);

            var song = new JukeboxSelectedMessage("requiem");
            entities.EventBus.RaiseLocalEvent(jukebox, song);
            var play = new JukeboxPlayingMessage();
            entities.EventBus.RaiseLocalEvent(jukebox, play);

            Assert.That(component.AudioStream, Is.Not.Null);
            var stream = component.AudioStream!.Value;
            Assert.That(entities.HasComponent<ReserveJukeboxAudioComponent>(stream), Is.True);
            Assert.That(entities.GetComponent<AudioComponent>(stream).Params.Volume,
                Is.EqualTo(ReserveJukeboxAudioComponent.PlaybackVolume));

            var track = server.ResolveDependency<IPrototypeManager>().Index<JukeboxPrototype>("requiem");
            var other = server.System<SharedAudioSystem>().PlayPvs(track.Path, jukebox, AudioParams.Default);
            Assert.That(other, Is.Not.Null);
            Assert.That(entities.HasComponent<ReserveJukeboxAudioComponent>(other!.Value.Entity), Is.False);
            entities.DeleteEntity(map.MapUid);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task LocalVolumeDoesNotChangeOtherStreams()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var client = pair.Client;
        var cfg = client.ResolveDependency<IConfigurationManager>();
        var entities = client.EntMan;
        var audio = client.System<SharedAudioSystem>();
        var volume = client.System<ReserveJukeboxVolumeSystem>();

        await client.WaitAssertion(() =>
        {
            var original = cfg.GetCVar(ReserveAudioCVars.JukeboxVolume);
            var track = client.ResolveDependency<IPrototypeManager>().Index<JukeboxPrototype>("requiem");
            var baseline = ReserveJukeboxAudioComponent.PlaybackVolume;
            var parameters = AudioParams.Default.WithVolume(baseline);
            var music = audio.PlayGlobal(track.Path, Filter.Local(), false, parameters);
            var other = audio.PlayGlobal(track.Path, Filter.Local(), false, parameters);
            Assert.That(music, Is.Not.Null);
            Assert.That(other, Is.Not.Null);
            entities.EnsureComponent<ReserveJukeboxAudioComponent>(music!.Value.Entity);

            try
            {
                foreach (var gain in new[] { 1f, 0.5f, 0f, 0.25f, 1f })
                {
                    cfg.SetCVar(ReserveAudioCVars.JukeboxVolume, gain);
                    volume.FrameUpdate(0f);
                    Assert.That(music.Value.Component.Params.Volume,
                        Is.EqualTo(baseline + SharedAudioSystem.GainToVolume(gain)).Within(0.001f));
                    Assert.That(other!.Value.Component.Params.Volume, Is.EqualTo(baseline));
                }

                cfg.SetCVar(ReserveAudioCVars.JukeboxVolume, 0f);
                var late = audio.PlayGlobal(track.Path, Filter.Local(), false, parameters);
                Assert.That(late, Is.Not.Null);
                entities.EnsureComponent<ReserveJukeboxAudioComponent>(late!.Value.Entity);
                volume.FrameUpdate(0f);
                Assert.That(float.IsNegativeInfinity(late.Value.Component.Params.Volume), Is.True);
                audio.Stop(late.Value.Entity);
            }
            finally
            {
                cfg.SetCVar(ReserveAudioCVars.JukeboxVolume, original);
                audio.Stop(music.Value.Entity);
                audio.Stop(other!.Value.Entity);
            }
        });

        await pair.CleanReturnAsync();
    }
}
