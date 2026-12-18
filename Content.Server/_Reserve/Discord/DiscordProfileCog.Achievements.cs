// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Robust.Shared.Network;

namespace Content.Server._Reserve.Discord;

public sealed partial class DiscordProfileCog
{
    // How many of the player's rarest achievements to list.
    private const int RarestAchievementCount = 3;

    /// <summary>
    /// Appends how many achievements the player has unlocked, and the rarest of them.
    /// </summary>
    private async Task AppendAchievements(StringBuilder output, NetUserId userId)
    {
        // Implemented in Content.Goobstation.Server, so it's resolved optionally.
        if (!IoCManager.Instance!.TryResolveType<IDiscordAchievementSource>(out var source))
            return;

        var achievements = await source.GetAchievements(userId);
        if (achievements.Count == 0)
            return;

        var unlocked = achievements.Where(achievement => achievement.UnlockedAt != null).ToList();

        output.AppendLine($"### {Loc.GetString("discord-profile-achievements")}");
        output.AppendLine(Loc.GetString("discord-profile-achievements-count",
            ("unlocked", unlocked.Count),
            ("total", achievements.Count)));

        // Rarity is a share of all players, refreshed by the game every so often; 0 means it isn't known yet.
        var rarest = unlocked
            .OrderBy(achievement => achievement.Rarity <= 0 ? float.MaxValue : achievement.Rarity)
            .ThenByDescending(achievement => achievement.UnlockedAt)
            .Take(RarestAchievementCount);

        foreach (var achievement in rarest)
        {
            var name = achievement.Name != null ? Loc.GetString(achievement.Name) : achievement.Id;
            output.AppendLine(achievement.Rarity > 0
                ? Loc.GetString("discord-profile-achievement-rarity",
                    ("name", name),
                    ("rarity", (achievement.Rarity * 100).ToString("0.#")))
                : Loc.GetString("discord-profile-achievement", ("name", name)));
        }
    }
}
