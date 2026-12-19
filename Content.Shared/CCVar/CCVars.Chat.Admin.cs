using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

public sealed partial class CCVars
{
    /// <summary>
    ///     The discord channel ID to send admin chat messages to (also receive them). This requires the Discord Integration to be enabled and configured.
    /// </summary>
    public static readonly CVarDef<string> AdminChatDiscordChannelId =
        CVarDef.Create("admin.chat_discord_channel_id", string.Empty, CVar.SERVERONLY);

    // Reserve edit start: Reserve Red - BanGuard
    /// <summary>
    ///     The discord channel ID to send admin logs to. This requires the Discord Integration to be enabled and configured.
    /// </summary>
    public static readonly CVarDef<string> AdminLogsDiscordChannelId =
        CVarDef.Create("admin.logs_discord_channel_id", string.Empty, CVar.SERVERONLY);
    // Reserve edit end: Reserve Red - BanGuard

    // Reserve edit start: Reserve Red - AdminGuard
    /// <summary>
    ///     Discord channel ID (bot) for the coin log: admin coin changes, transfers, token buys, round-end pay.
    ///     Falls back to the admin logs channel.
    /// </summary>
    public static readonly CVarDef<string> AdminCoinDiscordChannelId =
        CVarDef.Create("admin.coin_discord_channel_id", string.Empty, CVar.SERVERONLY);

    /// <summary>
    ///     What the coin log puts after amounts: plain text, or a Discord emoji like <c>&lt;:coin:1234567890&gt;</c>
    ///     (the bot has to be able to use it). Empty: the translated currency name (admin-guard-coin).
    /// </summary>
    public static readonly CVarDef<string> AdminCoinDiscordLabel =
        CVarDef.Create("admin.coin_discord_label", string.Empty, CVar.SERVERONLY);

    /// <summary>
    ///     Discord channel ID (bot) for admin security logs: admin sessions with IPs, host logins, blocked permission changes.
    ///     No fallback to other channels - keep it restricted.
    /// </summary>
    public static readonly CVarDef<string> AdminSecurityDiscordChannelId =
        CVarDef.Create("admin.security_discord_channel_id", string.Empty, CVar.SERVERONLY | CVar.CONFIDENTIAL);
    // Reserve edit end: Reserve Red - AdminGuard
}
