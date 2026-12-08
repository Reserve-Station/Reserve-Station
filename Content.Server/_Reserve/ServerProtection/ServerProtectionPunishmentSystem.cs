// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Sockets;
using Content.Server.Administration;
using Content.Server.Administration.Managers;
using Content.Server.Chat.Managers;
using Content.Server.GhostKick;
using Content.Shared.Database;
using Robust.Shared.Player;

namespace Content.Server._Reserve.ServerProtection;

/// <summary>
/// Punishments shared by the server protection systems.
/// </summary>
public sealed class ServerProtectionPunishmentSystem : EntitySystem
{
    [Dependency] private readonly IBanManager _banManager = default!;
    [Dependency] private readonly IPlayerLocator _locator = default!;
    [Dependency] private readonly IChatManager _chat = default!;
    [Dependency] private readonly GhostKickManager _ghostKickManager = default!;

    private ISawmill _log = default!;

    public override void Initialize()
    {
        base.Initialize();
        _log = Logger.GetSawmill("serverprotection.actions");
    }

    /// <summary>
    /// Bans the player by user id, last IP and last HWID.
    /// </summary>
    /// <param name="durationSeconds">Ban length; 0 or less is permanent.</param>
    public async void ApplyBan(ICommonSession player, string reason, int durationSeconds = 0)
    {
        if (string.IsNullOrWhiteSpace(player.Name))
            return;

        (IPAddress, int)? targetIP = null;
        ImmutableTypedHwid? targetHWid = null;

        var sessionData = await _locator.LookupIdAsync(player.UserId);
        if (sessionData != null)
        {
            if (sessionData.LastAddress is not null)
            {
                var prefix = sessionData.LastAddress.AddressFamily == AddressFamily.InterNetwork ? 32 : 64;
                targetIP = (sessionData.LastAddress, prefix);
            }

            targetHWid = sessionData.LastHWId;
        }

        uint? expires = durationSeconds <= 0 ? null : (uint)durationSeconds;

        _banManager.CreateServerBan(
            player.UserId,
            player.Name,
            null,
            targetIP,
            targetHWid,
            expires,
            NoteSeverity.High,
            reason
        );

        _log.Info($"{player.Name} ({player.UserId}) was banned: {reason}");
    }

    /// <summary>
    /// Kicks the player.
    /// </summary>
    public void KickPlayer(ICommonSession player, string reason)
    {
        _ghostKickManager.DoDisconnect(player.Channel, reason);
        _log.Info($"{player.Name} ({player.UserId}) was kicked: {reason}");
    }

    /// <summary>
    /// Deletes all messages sent by the player.
    /// </summary>
    public void DeleteMessages(ICommonSession player)
    {
        _chat.DeleteMessagesBy(player.UserId);
    }

    /// <summary>
    /// Sends an admin alert.
    /// </summary>
    public void SendAdminAlert(string message)
    {
        _chat.SendAdminAlert(message);
    }
}
