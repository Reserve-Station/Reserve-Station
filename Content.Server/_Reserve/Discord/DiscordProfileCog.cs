// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text;
using System.Threading.Tasks;
using Content.Server.Administration;
using Content.Server.Administration.Notes;
using Content.Server.Database;
using Content.Server.Players.PlayTimeTracking;
using Content.Goobstation.Common.ServerCurrency;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Content.Shared.CCVar;
using Content.Shared.Humanoid.Prototypes;
using Content.Goobstation.Shared.ServerCurrency;
using NetCord;
using NetCord.Rest;
using Robust.Server.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Enums;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using System.Linq;

namespace Content.Server._Reserve.Discord;

public sealed partial class DiscordProfileCog
{
    [Dependency] private readonly IPlayerLocator _playerLocator = default!;
    [Dependency] private readonly IServerDbManager _database = default!;
    [Dependency] private readonly ICommonCurrencyManager _currency = default!;
    [Dependency] private readonly IAdminNotesManager _notes = default!;
    [Dependency] private readonly IPrototypeManager _prototypes = default!;
    [Dependency] private readonly IConfigurationManager _configuration = default!;
    [Dependency] private readonly IPlayerManager _players = default!;
    [Dependency] private readonly PlayTimeTrackingManager _playTime = default!;

    // Discord's hard limit for embed descriptions.
    private const int MaxDescriptionLength = 4096;

    // How many commands may be in progress at once, across all users, so a burst can't pile up database work.
    private const int MaxConcurrentRequests = 8;

    // State below is only touched from the main thread (see DiscordLink.HandleProfileOnMainThread);
    // awaits resume there too, through the main thread's synchronization context.

    // When each Discord user may next use a command, keyed by (user, command).
    private readonly Dictionary<(ulong User, ProfilePart Part), DateTime> _cooldowns = new();

    // Discord users with a command in progress: one at a time each.
    private readonly HashSet<ulong> _inFlight = new();

    private static readonly Dictionary<Gender, string> GenderPronouns = new()
    {
        { Gender.Male, Loc.GetString("humanoid-profile-editor-pronouns-male-text") },
        { Gender.Female, Loc.GetString("humanoid-profile-editor-pronouns-female-text") },
        { Gender.Epicene, Loc.GetString("humanoid-profile-editor-pronouns-epicene-text") },
        { Gender.Neuter, Loc.GetString("humanoid-profile-editor-pronouns-neuter-text") },
    };

    public DiscordProfileCog()
    {
        IoCManager.InjectDependencies(this);
    }

    public async Task<InteractionCallback> HandleAsync(string command, string? player, ulong? memberId, ulong discordUserId, bool ephemeral, RestClient client, ulong guildId)
    {
        var part = command switch
        {
            "profile" => ProfilePart.All,
            "balance" => ProfilePart.Balance,
            "characters" => ProfilePart.Characters,
            "inventory" => ProfilePart.Inventory,
            "playtime" => ProfilePart.Playtime,
            _ => throw new InvalidOperationException($"Unknown profile command: {command}"),
        };

        if (_inFlight.Contains(discordUserId))
            return Respond(Loc.GetString("discord-profile-busy-user"), ephemeral: true);

        if (_inFlight.Count >= MaxConcurrentRequests)
            return Respond(Loc.GetString("discord-profile-busy"), ephemeral: true);

        if (_cooldowns.TryGetValue((discordUserId, part), out var availableAt) && availableAt > DateTime.UtcNow)
            return Respond(Loc.GetString("discord-profile-cooldown", ("time", RelativeTime(availableAt))), ephemeral: true);

        _inFlight.Add(discordUserId);
        try
        {
            return await BuildResponse(player, memberId, part, discordUserId, ephemeral, client, guildId);
        }
        finally
        {
            _inFlight.Remove(discordUserId);
        }
    }

    /// <summary>
    /// Starts the cooldown for a command. Only called once a profile is actually shown,
    /// so a mistyped ckey or an unlinked member doesn't lock the user out.
    /// </summary>
    private void StartCooldown(ulong discordUserId, ProfilePart part)
    {
        // The lengthy commands get the long cooldown, the rest a short anti-spam one.
        var cooldown = part is ProfilePart.All or ProfilePart.Playtime
            ? _configuration.GetCVar(CCVars.DiscordProfileCooldown)
            : _configuration.GetCVar(CCVars.DiscordCommandCooldown);

        if (cooldown <= 0)
            return;

        var now = DateTime.UtcNow;
        _cooldowns[(discordUserId, part)] = now.AddSeconds(cooldown);

        // Drop expired entries so the dictionary doesn't grow forever.
        foreach (var key in _cooldowns.Where(pair => pair.Value <= now).Select(pair => pair.Key).ToList())
            _cooldowns.Remove(key);
    }

    private async Task<InteractionCallback> BuildResponse(string? player, ulong? memberId, ProfilePart part, ulong discordUserId, bool ephemeral, RestClient client, ulong guildId)
    {
        NetUserId userId;
        string ckey;
        ulong? discordId;

        // Security: only connected players can check other players' profiles, to prevent abuse of the bot for scraping data.
        // If neither the player nor the member argument is given, we assume the user wants their own profile.
        var linkedId = await _database.GetLinkedPlayerId(discordUserId, default);
        if (linkedId == null)
            return Respond(Loc.GetString("discord-profile-player-required"), ephemeral);

        if (!string.IsNullOrWhiteSpace(player))
        {
            if (TryParseUserId(player, out userId))
            {
                ckey = (await _database.GetPlayerRecordByUserId(userId))?.LastSeenUserName ?? player;
            }
            else
            {
                var located = await _playerLocator.LookupIdByNameOrIdAsync(player);
                if (located == null)
                    return Respond(Loc.GetString("discord-profile-player-not-found", ("player", player)), ephemeral);

                userId = located.UserId;
                ckey = located.Username;
            }

            discordId = await _database.GetLinkedDiscordId(userId.UserId, default);
        }
        else if (memberId is { } member)
        {
            var memberUserId = await _database.GetLinkedPlayerId(member, default);
            if (memberUserId == null)
                return Respond(Loc.GetString("discord-profile-member-not-linked", ("member", Mention(member))), ephemeral);

            userId = memberUserId.Value;
            ckey = (await _database.GetPlayerRecordByUserId(userId))?.LastSeenUserName ?? userId.ToString();
            discordId = member;
        }
        else
        {
            userId = linkedId.Value;
            ckey = (await _database.GetPlayerRecordByUserId(userId))?.LastSeenUserName ?? userId.ToString();
            discordId = discordUserId;
        }

        // Security: someone else's profile is always shown privately, to prevent abuse of the bot for scraping data.
        if (userId != linkedId.Value)
            ephemeral = true;

        var guildMember = discordId == null ? null : await TryGetGuildUser(client, guildId, discordId.Value);

        var description = new StringBuilder();
        description.AppendLine(discordId == null
            ? Loc.GetString("discord-profile-discord-not-linked")
            : Loc.GetString("discord-profile-discord", ("mention", Mention(discordId.Value))));
        await AppendPresence(description, userId);

        if (part is ProfilePart.All)
            await AppendMaecenas(description, userId, guildMember);
        var preferences = part is ProfilePart.All or ProfilePart.Characters or ProfilePart.Playtime
            ? await _database.GetPlayerPreferencesAsync(userId, default)
            : null;

        if (part is ProfilePart.All or ProfilePart.Characters)
            AppendCharacters(description, preferences);
        if (part is ProfilePart.All or ProfilePart.Playtime)
            AppendPlaytime(description, await GetPlayTimes(userId), preferences, detailed: part == ProfilePart.Playtime);
        if (part is ProfilePart.All or ProfilePart.Balance)
        {
            description.AppendLine($"### {Loc.GetString("discord-profile-balance")}");
            // Not _currency.GetBalance: it blocks on the database, and this runs on the main thread.
            description.AppendLine(FormatBalance(await _database.GetServerCurrency(userId)));
        }
        if (part is ProfilePart.All or ProfilePart.Inventory)
            await AppendInventory(description, userId);
        if (part is ProfilePart.All)
            AppendPersonal(description, ckey);
        if (part is ProfilePart.All)
            await AppendAchievements(description, userId);

        StartCooldown(discordUserId, part);

        var text = description.ToString();
        if (text.Length > MaxDescriptionLength)
            text = text[..(MaxDescriptionLength - 1)] + "…";

        return Respond(new EmbedProperties
        {
            Title = Loc.GetString("discord-profile-title", ("ckey", ckey)),
            Description = text,
            Color = new NetCord.Color(_configuration.GetCVar(CCVars.DiscordEmbedColor)),
        }, ephemeral);
    }

    private static InteractionCallback Respond(string content, bool ephemeral)
    {
        return InteractionCallback.Message(new InteractionMessageProperties
        {
            Content = content,
            AllowedMentions = AllowedMentionsProperties.None,
            Flags = ephemeral ? MessageFlags.Ephemeral : null,
        });
    }

    private static InteractionCallback Respond(EmbedProperties embed, bool ephemeral)
    {
        return InteractionCallback.Message(new InteractionMessageProperties
        {
            Embeds = [embed],
            AllowedMentions = AllowedMentionsProperties.None,
            Flags = ephemeral ? MessageFlags.Ephemeral : null,
        });
    }

    private static string Mention(ulong discordId) => $"<@{discordId}>";

    // A Discord timestamp that every viewer sees in their own time zone, e.g. "3 days ago".
    private static string RelativeTime(DateTimeOffset time) => $"<t:{time.ToUnixTimeSeconds()}:R>";

    /// <summary>
    /// Appends whether the player is on the server right now, or when they last joined it.
    /// </summary>
    private async Task AppendPresence(StringBuilder output, NetUserId userId)
    {
        if (_players.TryGetSessionById(userId, out _))
        {
            output.AppendLine(Loc.GetString("discord-profile-online"));
            return;
        }

        // The record's last seen time is updated when the player connects, not when they leave.
        var record = await _database.GetPlayerRecordByUserId(userId);
        if (record != null)
            output.AppendLine(Loc.GetString("discord-profile-last-seen", ("time", RelativeTime(record.LastSeenTime))));
    }

    /// <summary>
    /// Formats a coin amount with the same label as the coin log (<c>admin.coin_discord_label</c>, e.g. a coin emoji),
    /// or the translated currency name if it's not set.
    /// </summary>
    private string FormatBalance(int amount)
    {
        var label = _configuration.GetCVar(CCVars.AdminCoinDiscordLabel);
        return string.IsNullOrWhiteSpace(label)
            ? _currency.Stringify(amount)
            : $"{amount} {label.Trim()}";
    }

    private static async Task<GuildUser?> TryGetGuildUser(RestClient client, ulong guildId, ulong discordId)
    {
        try
        {
            return await client.GetGuildUserAsync(guildId, discordId);
        }
        catch (RestException)
        {
            // Linked, but not a member of the guild (left, banned, etc.) or lookup otherwise failed.
            return null;
        }
    }

    private void AppendCharacters(StringBuilder output, PlayerPreferences? preferences)
    {
        output.AppendLine($"### {Loc.GetString("discord-profile-characters")}");
        if (preferences == null || preferences.Characters.Count == 0)
        {
            output.AppendLine(Loc.GetString("discord-profile-no-characters"));
            return;
        }

        foreach (var (_, profile) in preferences.Characters.OrderBy(pair => pair.Key))
        {
            if (profile is not HumanoidCharacterProfile humanoid)
                continue;

            var highJob = humanoid.JobPriorities.FirstOrDefault(pair => pair.Value == JobPriority.High).Key;
            var jobName = Loc.GetString("discord-profile-no-job");
            if (!string.IsNullOrEmpty(highJob.Id) && _prototypes.TryIndex(highJob, out JobPrototype? job))
            {
                jobName = humanoid.GetLocalizedAlternateTitle(highJob, _prototypes, _configuration)
                          ?? Loc.GetString(job.Name);
            }

            var speciesName = humanoid.Species;
            if (_prototypes.TryIndex<SpeciesPrototype>(humanoid.Species, out var species))
                speciesName = Loc.GetString(species.Name);

            if (!GenderPronouns.TryGetValue(humanoid.Gender, out var pronouns))
                pronouns = Loc.GetString("humanoid-profile-editor-pronouns-epicene-text");
            output.AppendLine(Loc.GetString("discord-profile-character",
                ("name", humanoid.Name),
                ("gender", pronouns),
                ("age", humanoid.Age),
                ("species", speciesName),
                ("job", jobName)));
        }
    }

    // Tokens whose shop listing is commented out (retired or seasonal), so bought ones still show.
    private static readonly (string ID, string Label, string AdminNote)[] OffSaleTokens =
    [
        ("HatToken", "gs-balanceui-shop-token-hat", "gs-balanceui-remark-token-hat"),
        ("PresentToken", "gs-balanceui-shop-token-present", "gs-balanceui-remark-token-present"),
    ];

    private async Task AppendInventory(StringBuilder output, NetUserId userId)
    {
        output.AppendLine($"### {Loc.GetString("discord-profile-inventory")}");
        var tokenMessages = _prototypes.EnumeratePrototypes<TokenListingPrototype>()
            .Select(listing => (listing.ID, listing.Label, listing.AdminNote))
            .Concat(OffSaleTokens)
            .DistinctBy(token => token.AdminNote)
            .ToDictionary(token => Loc.GetString(token.AdminNote));
        var remarks = await _notes.GetAllAdminRemarks(userId.UserId);
        var boughtTokens = remarks
            .Where(remark => tokenMessages.ContainsKey(remark.Message))
            .GroupBy(remark => tokenMessages[remark.Message])
            .OrderBy(group => group.Key.ID);

        if (!boughtTokens.Any())
        {
            output.AppendLine(Loc.GetString("discord-profile-no-tokens"));
            return;
        }

        foreach (var token in boughtTokens)
            output.AppendLine(Loc.GetString("discord-profile-token",
                ("token", Loc.GetString(token.Key.Label)),
                ("count", token.Count())));
    }

    private static bool TryParseUserId(string value, out NetUserId userId)
    {
        if (Guid.TryParse(value, out var guid))
        {
            userId = new NetUserId(guid);
            return true;
        }

        userId = default;
        return false;
    }

    private enum ProfilePart
    {
        All,
        Balance,
        Characters,
        Inventory,
        Playtime,
    }
}
