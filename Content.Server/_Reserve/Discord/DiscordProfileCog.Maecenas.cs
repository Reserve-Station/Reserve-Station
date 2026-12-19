// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Content.Goobstation.Common.Patrons;
using Content.Shared._Reserve.Maecenas;
using NetCord;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.Discord;

public sealed partial class DiscordProfileCog
{
    /// <summary>
    /// Appends the player's maecenas tiers, lobby message and post-round message, if they have any.
    /// Tiers come from the member's current Discord roles; if they aren't in the guild, from the last synced DB state.
    /// </summary>
    private async Task AppendMaecenas(StringBuilder output, NetUserId userId, GuildUser? member)
    {
        var patron = await _database.GetPatron(userId, default);

        IEnumerable<PatronTierPrototype> tiers;
        if (member != null)
        {
            tiers = _prototypes.EnumeratePrototypes<PatronTierPrototype>()
                .Where(tier => member.RoleIds.Contains(tier.DiscordRole));
        }
        else if (patron != null)
        {
            var tierIds = patron.TierAssignments.Count > 0
                ? patron.TierAssignments.Select(assignment => assignment.TierId)
                : [patron.TierId];

            tiers = tierIds
                .Select(id => _prototypes.GetPatronTierByDatabaseId(id))
                .OfType<PatronTierPrototype>();
        }
        else
        {
            tiers = [];
        }

        var tierNames = tiers
            .DistinctBy(tier => tier.ID)
            .OrderBy(tier => tier.Priority)
            .Select(tier => $"**{Loc.GetString(tier.Name)}**")
            .ToList();

        var lobbyMessage = patron?.LobbyMessage?.Message;
        var roundEndMessage = patron?.RoundEndNTShoutout?.Name;

        if (tierNames.Count == 0 && string.IsNullOrWhiteSpace(lobbyMessage) && string.IsNullOrWhiteSpace(roundEndMessage))
            return;

        output.AppendLine($"### {Loc.GetString("discord-profile-maecenas")}");
        if (tierNames.Count > 0)
            output.AppendLine(Loc.GetString("discord-profile-tiers", ("tiers", string.Join(", ", tierNames))));
        if (!string.IsNullOrWhiteSpace(lobbyMessage))
            output.AppendLine(Loc.GetString("discord-profile-lobby-message", ("message", lobbyMessage)));
        if (!string.IsNullOrWhiteSpace(roundEndMessage))
            output.AppendLine(Loc.GetString("discord-profile-round-end-message", ("message", roundEndMessage)));
    }

    /// <summary>
    /// Appends the player's personal (ckey-restricted) items, OOC icons, ghosts and job titles, if they have any.
    /// </summary>
    private void AppendPersonal(StringBuilder output, string ckey)
    {
        var lines = MaecenasPersonal.GetPersonalLines(_prototypes, ckey);
        if (lines.Count == 0)
            return;

        output.AppendLine($"### {Loc.GetString("discord-profile-personal")}");
        foreach (var line in lines)
            output.AppendLine(line);
    }
}
