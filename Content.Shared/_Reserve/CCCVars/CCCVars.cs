// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Configuration;

namespace Content.Shared._Reserve.CCCVars;

/// <summary>
///     Reserve modules console variables
/// </summary>
[CVarDefs]
// ReSharper disable once InconsistentNaming
public sealed class CCCVars
{
    /// <summary>
    /// Making everyone a pacifist at the end of a round.
    /// </summary>
    public static readonly CVarDef<bool> PeacefulRoundEnd =
        CVarDef.Create("game.peaceful_end", true, CVar.SERVERONLY);

    public static readonly CVarDef<bool> GhostTrailsEnabled =
        CVarDef.Create("ghost.trails_enabled", true, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    /// Use the tabbed Reserve ghost warp menu instead of the upstream warp list.
    /// </summary>
    public static readonly CVarDef<bool> GhostWarpMenuEnabled =
        CVarDef.Create("ghost.better_warp_menu_enabled", true, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    /// Whether non-admins see antagonists in the ghost warp menu. If false, the tab is hidden,
    /// antags without a job aren't listed anywhere, crew antags show as plain crew
    /// and locations loaded by antag game rules (nukie outpost, wizard den) are left out.
    /// </summary>
    public static readonly CVarDef<bool> GhostWarpMenuShowAntags =
        CVarDef.Create("ghost.better_warp_menu_show_antags", false, CVar.SERVERONLY);

    /// <summary>
    /// If true, the ghost warp menu also lists antags that have a crew job. Otherwise only antags without a job.
    /// Active admins always see them.
    /// </summary>
    public static readonly CVarDef<bool> GhostWarpMenuShowCrewAntags =
        CVarDef.Create("ghost.better_warp_menu_show_crew_antags", false, CVar.SERVERONLY);

    /// <summary>
    /// If true, the ghost warp menu also lists dead bodies their player can still return to.
    /// Active admins always see them.
    /// </summary>
    public static readonly CVarDef<bool> GhostWarpMenuShowDead =
        CVarDef.Create("ghost.better_warp_menu_show_dead", false, CVar.SERVERONLY);

    /// <summary>
    /// Whether non-admins see the ghosts tab of the ghost warp menu, listing other ghosts.
    /// Active admins always see it.
    /// </summary>
    public static readonly CVarDef<bool> GhostWarpMenuShowGhosts =
        CVarDef.Create("ghost.better_warp_menu_show_ghosts", true, CVar.SERVERONLY);

    /// <summary>
    /// If true, the ghosts tab of the ghost warp menu also lists admin ghosts. Active admins always see them.
    /// </summary>
    public static readonly CVarDef<bool> GhostWarpMenuShowAdminGhosts =
        CVarDef.Create("ghost.better_warp_menu_show_admin_ghosts", false, CVar.SERVERONLY);
}
