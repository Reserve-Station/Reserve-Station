using Robust.Shared.Configuration;

namespace Content.Shared._Reserve.CCCVars;

[CVarDefs]
public sealed class ReserveAudioCVars
{
    /// <summary>
    /// Локальная громкость музыкальных автоматов, бумбоксов, проигрывателей и радио.
    /// </summary>
    public static readonly CVarDef<float> JukeboxVolume =
        CVarDef.Create("audio.jukebox_volume", 1f, CVar.CLIENTONLY | CVar.ARCHIVE);
}
