using Robust.Shared.Configuration;

namespace Content.Shared._Reserve.CCCVars;

public sealed partial class CCCVars
{
    /// <summary>
    ///     Whether wall stains are rendered on the client.
    /// </summary>
    public static readonly CVarDef<bool> GraphicsWallStains =
        CVarDef.Create("graphics.wall_stains", true, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Whether sun shadows are rendered on planet maps.
    /// </summary>
    public static readonly CVarDef<bool> GraphicsSunShadows =
        CVarDef.Create("graphics.sun_shadows", true, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Whether floor/wall decals are rendered on the client.
    /// </summary>
    public static readonly CVarDef<bool> GraphicsDecals =
        CVarDef.Create("graphics.decals", true, CVar.CLIENTONLY | CVar.ARCHIVE);
}
