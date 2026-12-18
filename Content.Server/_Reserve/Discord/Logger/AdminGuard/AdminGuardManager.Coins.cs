// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server._Reserve.Discord.Logger;
using Content.Shared.CCVar;
using Robust.Shared.Network;

namespace Content.Server._Reserve.Discord.AdminGuard;

/// <summary>
///     Coin log: every coin change the game makes, one line each (<see cref="CoinLog"/>; round-end pay is
///     paid and handed over by <c>RoundCoinsSystem</c>), sent to
///     <c>admin.coin_discord_channel_id</c> or <c>discord.admin_coin_webhook</c>.
/// </summary>
public sealed partial class AdminGuardManager
{
    private const DiscordLogChannel CoinChannel = DiscordLogChannel.AdminCoins;

    /// <summary>
    ///     What goes after amounts: <c>admin.coin_discord_label</c> (plain text or an emoji like <c>&lt;:coin:1234&gt;</c>),
    ///     or the translated currency (РК / GC) if it's not set.
    /// </summary>
    private string Coin => _cfg.GetCVar(CCVars.AdminCoinDiscordLabel) is { } label && !string.IsNullOrWhiteSpace(label)
        ? label.Trim()
        : Loc.GetString("admin-guard-coin");

    public void AdminCurrencyChanged(NetUserId target, AdminCurrencyAction action, int before, int after, DiscordLogActor admin)
    {
        _ = _logger.Guarded(async () =>
        {
            var title = Loc.GetString(action switch
            {
                AdminCurrencyAction.Add => "admin-guard-coin-add",
                AdminCurrencyAction.Remove => "admin-guard-coin-remove",
                _ => "admin-guard-coin-set",
            });

            var line = CoinLog.Line("🛠️", title,
                $"{await _logger.ActorLabel(admin)} → {await _logger.PlayerLabel(target)}",
                CoinLog.Change(after - before, before, after, Coin));

            await _logger.SendText(line, CoinChannel);
        });
    }

    public void CurrencyTransferred(NetUserId from, NetUserId to, int amount, int fromAfter, int toAfter)
    {
        _ = _logger.Guarded(async () =>
        {
            var line = CoinLog.Line("💸", Loc.GetString("admin-guard-coin-transfer"),
                $"{await _logger.PlayerLabel(from)} {CoinLog.Balances(fromAfter + amount, fromAfter)}"
                + $" → {await _logger.PlayerLabel(to)} {CoinLog.Balances(toAfter - amount, toAfter)}",
                $"{amount} {Coin}");

            await _logger.SendText(line, CoinChannel);
        });
    }

    public void TokenBought(NetUserId player, string token, int price, int after)
    {
        _ = _logger.Guarded(async () =>
        {
            var line = CoinLog.Line("🎟️", Loc.GetString("admin-guard-coin-token"),
                await _logger.PlayerLabel(player),
                token,
                CoinLog.Change(-price, after + price, after, Coin));

            await _logger.SendText(line, CoinChannel);
        });
    }

    public void TokenRefunded(NetUserId player, string token, int price, int after)
    {
        _ = _logger.Guarded(async () =>
        {
            var line = CoinLog.Line("↩️", Loc.GetString("admin-guard-coin-token-refund"),
                await _logger.PlayerLabel(player),
                token,
                CoinLog.Change(price, after - price, after, Coin));

            await _logger.SendText(line, CoinChannel);
        });
    }

    public void RoundPayoutsDone(int roundId, IReadOnlyList<RoundPayouts.Payout> payouts)
    {
        if (payouts.Count == 0)
            return;

        _ = _logger.Guarded(async () =>
        {
            var coin = Coin;
            var lines = new List<string>(payouts.Count);
            var total = 0;
            var unpaid = 0;

            foreach (var payout in payouts)
            {
                string change;
                if (payout.After is { } after)
                {
                    total += payout.Total;
                    change = CoinLog.Change(payout.Total, after - payout.Total, after, coin);
                }
                else
                {
                    unpaid++;
                    change = $"{CoinLog.Signed(payout.Total)} {coin} ({Loc.GetString("admin-guard-coin-round-failed")})";
                }

                var shift = payout.Shift == 0
                    ? null
                    : payout.Job is { } job
                        ? Loc.GetString("admin-guard-coin-round-shift-job", ("job", job), ("amount", CoinLog.Signed(payout.Shift)))
                        : Loc.GetString("admin-guard-coin-round-shift", ("amount", CoinLog.Signed(payout.Shift)));
                var objectives = payout.Objectives == 0
                    ? null
                    : Loc.GetString("admin-guard-coin-round-objectives", ("amount", CoinLog.Signed(payout.Objectives)));

                lines.Add(string.Join(CoinLog.Separator, new[]
                {
                    await _logger.PlayerLabel(payout.Player, payout.Name),
                    change,
                    shift,
                    objectives,
                }.Where(part => part != null)));
            }

            var header = CoinLog.Line("💼", Loc.GetString("admin-guard-coin-round", ("round", roundId.ToString())),
                Loc.GetString("admin-guard-coin-round-players", ("count", payouts.Count)),
                Loc.GetString("admin-guard-coin-round-total", ("total", $"{CoinLog.Signed(total)} {coin}")),
                unpaid == 0 ? null : Loc.GetString("admin-guard-coin-round-unpaid", ("count", unpaid)));

            foreach (var message in CoinLog.SplitMessages(header, lines, DiscordLogger.TextLimit))
                await _logger.SendText(message, CoinChannel);
        });
    }
}
