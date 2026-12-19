// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Threading.Tasks;
using Content.Goobstation.Server.Achievements;
using Content.Goobstation.Shared.Achievements;
using Content.Server._Reserve.Discord;
using Content.Server.Database;
using Robust.Server.Player;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;

namespace Content.Goobstation.Server._Reserve.Achievements;

/// <inheritdoc/>
public sealed partial class DiscordAchievementSource : IDiscordAchievementSource
{
    [Dependency] private AchievementManager _achievements = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IServerDbManager _db = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    public async Task<List<AchievementData>> GetAchievements(NetUserId userId)
    {
        if (_players.TryGetSessionById(userId, out var session) && _achievements.IsLoaded(session))
            return _achievements.BuildState(session);

        var rows = (await _db.GetAchievementProgressAsync(userId))
            .ToDictionary(row => row.AchievementId);

        // Same as AchievementManager.BuildData, but from the database rows.
        return _proto.EnumeratePrototypes<AchievementPrototype>()
            .Select(proto =>
            {
                rows.TryGetValue(proto.ID, out var row);
                var revealed = row?.UnlockedAt != null || !proto.Hidden;

                return new AchievementData(
                    proto.ID,
                    revealed ? proto.Name.Id : null,
                    revealed ? proto.Description.Id : null,
                    revealed ? proto.Icon : null,
                    proto.Category,
                    Math.Min(row?.Progress ?? 0, proto.Condition.Count),
                    proto.Condition.Count,
                    row?.UnlockedAt,
                    _achievements.GetRarity(proto.ID));
            })
            .ToList();
    }
}
