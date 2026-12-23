// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Content.Shared._Reserve.ServerProtection.Chat;
using Content.Shared.Administration.Managers;
using Content.Shared.CCVar;
using Robust.Shared.Configuration;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.ServerProtection.Chat;

/// <summary>
/// Punishes players for banned words in OOC, LOOC and dead chat
/// (see <c>Prototypes/_Reserve/ServerProtection/chat_protection.yml</c>).
/// IC is not checked here: chat sanitization covers it.
/// </summary>
public sealed class ChatProtectionSystem : EntitySystem
{
    [Dependency] private readonly IConfigurationManager _cfg = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly ISharedAdminManager _admin = default!;
    [Dependency] private readonly ServerProtectionPunishmentSystem _punishment = default!;

    private const string Channel = "OOC";
    private static readonly ProtoId<ChatProtectionListPrototype> WordList = "OOC_BannedWords";

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(250);

    private readonly List<Regex> _patterns = new();
    private bool _cached;

    private bool _enabled;
    private bool _banEnabled;
    private bool _kickEnabled;
    private bool _deleteMessagesEnabled;
    private int _banDuration;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnPrototypesReloaded);

        Subs.CVar(_cfg, CCVars.ChatOocProtectionEnabled, value => _enabled = value, true);
        Subs.CVar(_cfg, CCVars.ChatOocProtectionBanEnabled, value => _banEnabled = value, true);
        Subs.CVar(_cfg, CCVars.ChatOocProtectionKickEnabled, value => _kickEnabled = value, true);
        Subs.CVar(_cfg, CCVars.ChatOocProtectionDeleteMessagesEnabled, value => _deleteMessagesEnabled = value, true);
        Subs.CVar(_cfg, CCVars.ChatOocProtectionBanDuration, value => _banDuration = value, true);
    }

    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (args.WasModified<ChatProtectionListPrototype>())
            _cached = false;
    }

    private void EnsureCache()
    {
        if (_cached)
            return;

        _patterns.Clear();
        _cached = true;

        if (!_proto.TryIndex(WordList, out var list))
            return;

        foreach (var pattern in list.Patterns)
        {
            try
            {
                _patterns.Add(new Regex(pattern,
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled,
                    RegexTimeout));
            }
            catch (ArgumentException e)
            {
                Log.Error($"Invalid OOC banned word pattern '{pattern}': {e.Message}");
            }
        }

        Log.Info($"Cached {_patterns.Count} OOC banned word patterns.");
    }

    /// <summary>
    /// Checks an out-of-character message: OOC, LOOC or dead chat.
    /// </summary>
    /// <returns>True if the message was blocked and the sender punished.</returns>
    public bool CheckOOCMessage(string message, ICommonSession? session)
    {
        if (!_enabled || session == null || string.IsNullOrWhiteSpace(message))
            return false;

        EnsureCache();

        if (!TryFindWord(message, out var word))
            return false;

        HandleViolation(session, word);
        return true;
    }

    private bool TryFindWord(string message, [NotNullWhen(true)] out string? found)
    {
        foreach (var regex in _patterns)
        {
            try
            {
                var match = regex.Match(message);
                if (!match.Success)
                    continue;

                found = match.Value.Trim();
                return true;
            }
            catch (RegexMatchTimeoutException)
            {
                Log.Warning($"OOC banned word pattern '{regex}' timed out");
            }
        }

        found = null;
        return false;
    }

    private void HandleViolation(ICommonSession player, string word)
    {
        Log.Info($"{player.Name} ({player.UserId}) used a banned word in {Channel}: '{word}'");

        if (_deleteMessagesEnabled)
            _punishment.DeleteMessages(player);

        // Admins are checked too, in case an account gets compromised, but they are kicked instead of banned.
        var isAdmin = _admin.IsAdmin(player, true);

        if (_banEnabled && !isAdmin)
        {
            _punishment.SendAdminAlert(Loc.GetString("chat-protection-admin-announcement-ban-reason",
                ("player", player.Name),
                ("word", word),
                ("channel", Channel)));
            _punishment.ApplyBan(player,
                Loc.GetString("chat-protection-ban-reason", ("word", word), ("channel", Channel)),
                _banDuration);
        }
        else if (_kickEnabled || _banEnabled)
        {
            _punishment.SendAdminAlert(Loc.GetString("chat-protection-admin-announcement-kick-reason",
                ("player", player.Name),
                ("word", word),
                ("channel", Channel)));
            _punishment.KickPlayer(player,
                Loc.GetString("chat-protection-kick-reason", ("word", word), ("channel", Channel)));
        }
        else
        {
            // No punishment configured: the message is still blocked, so let the admins know.
            _punishment.SendAdminAlert(Loc.GetString("chat-protection-admin-announcement-blocked",
                ("player", player.Name),
                ("word", word),
                ("channel", Channel)));
        }
    }
}
