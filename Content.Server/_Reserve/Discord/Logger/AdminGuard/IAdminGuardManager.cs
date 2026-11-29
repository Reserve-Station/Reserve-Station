// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server._Reserve.Discord.Logger;
using Content.Server.Database;
using Content.Shared.Administration;
using Robust.Shared.Network;

namespace Content.Server._Reserve.Discord.AdminGuard;

public enum AdminCurrencyAction
{
    Add,
    Remove,
    Set,
}

public enum AdminFreezeAction
{
    Freeze,
    Unfreeze,
    FreezeAndMute,
}

public enum AdminStatusChange
{
    LoggedIn,
    LoggedOut,
    Deadmined,
    Readmined,
}

/// <summary>
///     Where a session's admin perms came from. Anything but <see cref="Database"/> is full host access.
/// </summary>
public enum AdminLoginSource
{
    Database,
    LocalHost,
    HostUser,
    PromoteHost,
}

/// <summary>
///     Название и флаги группы прав.
/// </summary>
public readonly record struct AdminRankData(string Name, AdminFlags Flags);

/// <summary>
///     Права конкретного админа: титул, группа, свои флаги и приостановка.
/// </summary>
public readonly record struct AdminPermsData(string? Title, string? Rank, AdminFlags Pos, AdminFlags Neg, bool Suspended);

/// <summary>
///     Reserve Red - AdminGuard: отправляет в Discord действия, полезные админам.
///     Разовые действия (права, наигранное время, привязки) уходят embed'ом в админские логи, монеты - строкой в лог монет,
///     обычные события (кик, заморозка, вход/выход админов и т.п.) - обычным текстом в админ-чат.
///     Все методы не бросают исключений и не блокируют вызывающий код.
/// </summary>
public interface IAdminGuardManager
{
    void Initialize();

    #region Админские логи (embed)

    /// <summary>
    ///     Изменено наигранное время игрока: добавлено (<paramref name="overwrite"/> = false) или перезаписано.
    /// </summary>
    void PlaytimeChanged(NetUserId target, IReadOnlyCollection<(string Tracker, TimeSpan Time)> changes, bool overwrite, DiscordLogActor admin);

    void AdminRankAdded(AdminRankData rank, DiscordLogActor admin);

    void AdminRankUpdated(AdminRankData oldRank, AdminRankData newRank, DiscordLogActor admin);

    void AdminRankRemoved(AdminRankData rank, DiscordLogActor admin);

    void AdminPermsAdded(NetUserId user, AdminPermsData perms, DiscordLogActor admin);

    void AdminPermsUpdated(NetUserId user, AdminPermsData oldPerms, AdminPermsData newPerms, DiscordLogActor admin);

    void AdminPermsRemoved(NetUserId user, DiscordLogActor admin);

    /// <summary>
    ///     Alert: a rejected permissions panel request.
    /// </summary>
    void PermissionsViolation(DiscordLogActor actor, string reasonLocId, NetUserId? target = null);

    /// <summary>
    ///     Admin perms applied to a session: login (<paramref name="oldFlags"/> = null) or reload.
    ///     Always sent, including stealth admins, so perms granted outside the panel are still visible.
    /// </summary>
    void AdminSessionLoaded(DiscordLogActor admin, AdminFlags? oldFlags, AdminFlags flags, string? title, AdminLoginSource source, string? address, bool active, bool stealth);

    /// <summary>
    ///     The promotehost command was run.
    /// </summary>
    void HostPromoted(DiscordLogActor target, DiscordLogActor by);

    void DiscordAccountLinked(NetUserId player, ulong discordId);

    /// <summary>
    ///     <paramref name="player"/> может быть null, если аккаунт уже не привязан к игроку.
    /// </summary>
    void DiscordAccountUnlinked(NetUserId? player, ulong discordId);

    #endregion

    #region Coin log (one line per event, DiscordLogChannel.AdminCoins)

    /// <summary>
    ///     An admin changed a player's balance (balance:add/rem/set).
    /// </summary>
    void AdminCurrencyChanged(NetUserId target, AdminCurrencyAction action, int before, int after, DiscordLogActor admin);

    /// <summary>
    ///     A player sent coins to another player. The balances are each player's after the transfer.
    /// </summary>
    void CurrencyTransferred(NetUserId from, NetUserId to, int amount, int fromAfter, int toAfter);

    /// <summary>
    ///     A player bought a token in the coin shop. <paramref name="token"/> is its localized name.
    /// </summary>
    void TokenBought(NetUserId player, string token, int price, int after);

    /// <summary>
    ///     Coins paid at round end: shift pay, or an objective reward (<paramref name="objective"/>). Only collected;
    ///     <see cref="RoundPayoutsDone"/> sends them all as one list, one line per player.
    /// </summary>
    void RoundPayout(NetUserId player, int amount, int after, string? job, bool objective);

    /// <summary>
    ///     Sends the round-end list collected by <see cref="RoundPayout"/> and starts over. Nothing if nobody was paid.
    /// </summary>
    void RoundPayoutsDone(int roundId);

    #endregion

    #region Админ-чат (обычный текст)

    void PlayerKicked(DiscordLogActor target, string? reason, DiscordLogActor admin);

    void PlayerFrozen(DiscordLogActor target, AdminFreezeAction action, DiscordLogActor admin);

    void AdminStatusChanged(AdminStatusChange change, string name, string? title = null);

    /// <summary>
    ///     Зашёл игрок с активным наблюдением (watchlist).
    /// </summary>
    void WatchlistPlayerJoined(NetUserId player, AdminWatchlistRecord watchlist);

    /// <summary>
    ///     Игрок пытается подключиться с UserID другого аккаунта.
    /// </summary>
    void UserIdMismatch(string name, string mainName);

    #endregion
}
