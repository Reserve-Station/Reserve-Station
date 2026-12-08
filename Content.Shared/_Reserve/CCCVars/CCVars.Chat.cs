// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

/// <summary>
/// Reserve chat moderation: chat sanitization, brainrot and grammar triggers, OOC protection.
/// </summary>
public sealed partial class CCVars
{
    #region Chat sanitization
    // Server-side, IC only. Applied to the message before it is sent.

    /// <summary>
    /// Turn emote shorthands (":)", "лол", "хд" and so on) into emotes. Also required for word replacements.
    /// Upstream CVar, moved here from CCVars.Chat.cs.
    /// </summary>
    public static readonly CVarDef<bool> ChatSanitizerEnabled =
        CVarDef.Create("chat.chat_sanitizer_enabled", true, CVar.SERVERONLY);

    /// <summary>
    /// Replace slang with proper words (the chatsanitize replacement accent).
    /// </summary>
    public static readonly CVarDef<bool> ChatSanitizerWordReplacementsEnabled =
        CVarDef.Create("chat.chat_sanitizer_word_replacements_enabled", true, CVar.SERVERONLY);

    #endregion

    #region Brainrot and grammar triggers
    // Client-side soft warnings before an IC message is sent (Prototypes/_Reserve/ChatTrigger).

    /// <summary>
    /// Warn about brainrot triggers (prototypes and admin-added database triggers) in IC chat.
    /// </summary>
    public static readonly CVarDef<bool> ChatBrainrotEnabled =
        CVarDef.Create("chat.brainrot_enabled", true, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    /// Warn about grammar triggers in IC chat.
    /// </summary>
    public static readonly CVarDef<bool> ChatGrammarEnabled =
        CVarDef.Create("chat.grammar_enabled", true, CVar.SERVER | CVar.REPLICATED);

    #endregion

    #region OOC protection
    // Punishes banned words in OOC, LOOC and dead chat (Prototypes/_Reserve/ServerProtection/chat_protection.yml).
    // Neither chat sanitization nor brainrot triggers check these channels.

    /// <summary>
    /// Block banned words in OOC, LOOC and dead chat.
    /// </summary>
    public static readonly CVarDef<bool> ChatOocProtectionEnabled =
        CVarDef.Create("chat.ooc_protection_enabled", true, CVar.SERVERONLY);

    /// <summary>
    /// Ban the player for a banned word. Admins (also deadminned) are kicked instead.
    /// </summary>
    public static readonly CVarDef<bool> ChatOocProtectionBanEnabled =
        CVarDef.Create("chat.ooc_protection_ban_enabled", false, CVar.SERVERONLY);

    /// <summary>
    /// Kick the player for a banned word (if ban is disabled). With both off, the message is only blocked and admins are alerted.
    /// </summary>
    public static readonly CVarDef<bool> ChatOocProtectionKickEnabled =
        CVarDef.Create("chat.ooc_protection_kick_enabled", true, CVar.SERVERONLY);

    /// <summary>
    /// Delete all chat messages by the violating player.
    /// </summary>
    public static readonly CVarDef<bool> ChatOocProtectionDeleteMessagesEnabled =
        CVarDef.Create("chat.ooc_protection_delete_messages_enabled", false, CVar.SERVERONLY);

    /// <summary>
    /// Duration of the ban in seconds. Set to 0 for permanent ban.
    /// </summary>
    public static readonly CVarDef<int> ChatOocProtectionBanDuration =
        CVarDef.Create("chat.ooc_protection_ban_duration", 0, CVar.SERVERONLY);

    #endregion
}
