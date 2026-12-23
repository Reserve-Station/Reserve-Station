using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

public sealed partial class CCVars
{
    /// <summary>
    /// Local volume of jukeboxes, boomboxes, vinyl players and station radios.
    /// </summary>
    public static readonly CVarDef<float> JukeboxVolume =
        CVarDef.Create("audio.jukebox_volume", 1f, CVar.CLIENTONLY | CVar.ARCHIVE);
}
