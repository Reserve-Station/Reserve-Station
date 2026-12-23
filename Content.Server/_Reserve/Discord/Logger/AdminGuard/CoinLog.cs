// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using System.Linq;
using Robust.Shared.Network;

namespace Content.Server._Reserve.Discord.AdminGuard;

/// <summary>
///     Reserve Red - AdminGuard: building blocks of the coin log, one line per event in the same style as the
///     Discord bot's own coin log: <c>🛠️ **action** · who · +100 РК (50 -> 150)</c>. No Loc or IoC, so they're unit tested.
/// </summary>
public static class CoinLog
{
    public const string Separator = " · ";

    /// <summary>
    ///     <c>+5</c>, <c>-5</c>, <c>+0</c>.
    /// </summary>
    public static string Signed(int amount)
    {
        return amount.ToString("+0;-0;+0", CultureInfo.InvariantCulture);
    }

    /// <summary>
    ///     <c>(150 -> 50)</c>.
    /// </summary>
    public static string Balances(int before, int after)
    {
        return $"({before} -> {after})";
    }

    /// <summary>
    ///     <c>+100 РК (50 -> 150)</c>.
    /// </summary>
    public static string Change(int delta, int before, int after, string coin)
    {
        return $"{Signed(delta)} {coin} {Balances(before, after)}";
    }

    /// <summary>
    ///     <c>🛠️ **action** · part · part</c>; empty parts are skipped.
    /// </summary>
    public static string Line(string emoji, string action, params string?[] parts)
    {
        return string.Join(Separator, parts.Where(p => !string.IsNullOrEmpty(p)).Prepend($"{emoji} **{action}**"));
    }

    /// <summary>
    ///     Splits a header and its lines into messages of at most <paramref name="limit"/> characters, breaking only
    ///     between lines. The header is only in the first message; a single line over the limit is cut.
    /// </summary>
    public static List<string> SplitMessages(string header, IEnumerable<string> lines, int limit)
    {
        var messages = new List<string>();
        var current = Cut(header, limit);

        foreach (var raw in lines)
        {
            var line = Cut(raw, limit);
            if (current.Length + 1 + line.Length > limit)
            {
                messages.Add(current);
                current = line;
            }
            else
            {
                current += "\n" + line;
            }
        }

        messages.Add(current);
        return messages;
    }

    private static string Cut(string text, int limit)
    {
        return text.Length <= limit ? text : text[..limit];
    }
}

/// <summary>
///     Coins earned at round end, merged per player: shift pay (ServerCurrencySystem) and objective rewards
///     (ObjectivesSystem) are added separately, then each player is paid once and logged as one line.
/// </summary>
public sealed class RoundPayouts
{
    public sealed class Payout
    {
        public readonly NetUserId Player;
        public int Shift;
        public int Objectives;
        public string? Job;
        public string? Name; // Known for online players, saves a DB query

        /// <summary>
        ///     The balance right after the payment; null until it's paid, or if it failed.
        /// </summary>
        public int? After;

        public Payout(NetUserId player)
        {
            Player = player;
        }

        public int Total => Shift + Objectives;

        public int? Before => After - Total;
    }

    private readonly Dictionary<NetUserId, Payout> _payouts = new();

    public int Count => _payouts.Count;

    public void Add(NetUserId player, int amount, bool objective, string? job = null, string? name = null)
    {
        if (amount == 0)
            return;

        if (!_payouts.TryGetValue(player, out var payout))
        {
            payout = new Payout(player);
            _payouts[player] = payout;
        }

        payout.Name ??= name;

        if (objective)
        {
            payout.Objectives += amount;
        }
        else
        {
            payout.Shift += amount;
            payout.Job ??= job;
        }
    }

    /// <summary>
    ///     Everyone added since the last call, biggest total first. Starts over.
    /// </summary>
    public List<Payout> Take()
    {
        var list = _payouts.Values.OrderByDescending(p => p.Total).ToList();
        _payouts.Clear();
        return list;
    }
}
