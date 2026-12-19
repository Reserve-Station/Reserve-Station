// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Threading.Tasks;
using Content.Goobstation.Shared.Achievements;
using Robust.Shared.Network;

namespace Content.Server._Reserve.Discord;

/// <summary>
/// Gives the Discord profile access to achievements, which live in Content.Goobstation.Server
/// (that project references this one, not the other way around).
/// </summary>
public interface IDiscordAchievementSource
{
    /// <summary>
    /// Every achievement with the player's progress: live data for a connected player
    /// (it's only saved on disconnect), the database otherwise.
    /// </summary>
    Task<List<AchievementData>> GetAchievements(NetUserId userId);
}
