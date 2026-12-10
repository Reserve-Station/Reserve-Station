// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Content.Goobstation.Common.Patrons;
using Content.Shared._White.CustomGhostSystem;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Preferences.Loadouts.Effects;
using Content.Shared.Roles;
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
    /// Appends the player's personal (ckey-restricted) ghosts and loadout items, if they have any.
    /// </summary>
    private void AppendPersonal(StringBuilder output, string ckey)
    {
        var ghosts = _prototypes.EnumeratePrototypes<CustomGhostPrototype>()
            .Where(ghost => ghost.Restrictions?.OfType<CkeyRestriction>().Any(restriction => MatchesCkey(restriction.Ckey, ckey)) == true)
            .Select(ghost => ghost.DisplayName)
            .Distinct()
            .ToList();

        var items = _prototypes.EnumeratePrototypes<LoadoutPrototype>()
            .Where(loadout => loadout.Effects.OfType<CkeyRequirementLoadoutEffect>().Any(effect => MatchesCkey(effect.Ckey, ckey)))
            .SelectMany(GetLoadoutItems)
            .Distinct()
            .Select(id => _prototypes.TryIndex<EntityPrototype>(id, out var entity) ? entity.Name : id)
            .Distinct()
            .ToList();

        if (ghosts.Count == 0 && items.Count == 0)
            return;

        output.AppendLine($"### {Loc.GetString("discord-profile-personal")}");
        if (ghosts.Count > 0)
            output.AppendLine(Loc.GetString("discord-profile-ghost", ("name", string.Join(", ", ghosts))));
        if (items.Count > 0)
            output.AppendLine(Loc.GetString("discord-profile-items", ("items", string.Join(", ", items))));
    }

    private IEnumerable<string> GetLoadoutItems(LoadoutPrototype loadout)
    {
        var sources = new List<IEquipmentLoadout> { loadout };
        if (loadout.StartingGear is { } gearId && _prototypes.TryIndex(gearId, out var gear))
            sources.Add(gear);

        foreach (var source in sources)
        {
            foreach (var item in source.Equipment.Values)
                yield return item.Id;
            foreach (var item in source.Storage.Values.SelectMany(items => items))
                yield return item.Id;
            foreach (var item in source.Inhand)
                yield return item.Id;
        }
    }

    /// <summary>
    /// Matches a ckey the same way <see cref="CkeyRequirementLoadoutEffect"/> and <see cref="CkeyRestriction"/> do.
    /// </summary>
    private static bool MatchesCkey(IEnumerable<string> ckeys, string ckey)
    {
        var name = ckey.ToLowerInvariant();
        if (name.StartsWith("localhost@"))
            name = name[10..];

        return ckeys.Any(test => test.ToLowerInvariant() == name);
    }
}
