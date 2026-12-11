using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

public sealed partial class CCVars
{
    /// <summary>
    ///     Screen shake intensity slider for explosions.
    ///     Goes from 0 (no explosion shake) to 1 (regular amounts of explosion shake).
    /// </summary>
    public static readonly CVarDef<float> ExplosionScreenShakeIntensity =
        CVarDef.Create("accessibility.explosion_screen_shake_intensity", 1f, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Screen shake intensity slider for melee attacks and incoming melee hits.
    ///     Goes from 0 (no melee shake) to 1 (regular amounts of melee shake).
    /// </summary>
    public static readonly CVarDef<float> MeleeScreenShakeIntensity =
        CVarDef.Create("accessibility.melee_screen_shake_intensity", 1f, CVar.CLIENTONLY | CVar.ARCHIVE);
}
