// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Configuration;

namespace Content.Shared._Reserve.CCCVars;

/// <summary>
///     Reserve modules console variables
/// </summary>
[CVarDefs]
// ReSharper disable once InconsistentNaming
public sealed partial class CCCVars
{
    /// <summary>
    /// Making everyone a pacifist at the end of a round.
    /// </summary>
    public static readonly CVarDef<bool> PeacefulRoundEnd =
        CVarDef.Create("game.peaceful_end", true, CVar.SERVERONLY);

    public static readonly CVarDef<bool> GhostTrailsEnabled =
        CVarDef.Create("ghost.trails_enabled", true, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Whether the player has already dismissed the new player setup guide.
    /// </summary>
    public static readonly CVarDef<bool> NewPlayerGuideSeen =
        CVarDef.Create("ui.new_player_guide_seen", false, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    /// Special audio volume like fear sounds.
    /// </summary>
    public static readonly CVarDef<float> SpecialAudioVolume =
        CVarDef.Create("reserve.special_audio_volume", 1f, CVar.ARCHIVE | CVar.CLIENTONLY);
}
