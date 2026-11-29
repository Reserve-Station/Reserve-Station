// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using Content.Server._Reserve.Discord.AdminGuard;
using NUnit.Framework;
using Robust.Shared.Network;

namespace Content.Tests.Server._Reserve;

/// <summary>
///     Reserve Red - AdminGuard: the coin log's lines look like the Discord bot's ones.
/// </summary>
public sealed class CoinLogTest
{
    [Test]
    [TestCase(100, 50, 150, "+100 РК (50 -> 150)")]
    [TestCase(-100, 150, 50, "-100 РК (150 -> 50)")]
    [TestCase(0, 7, 7, "+0 РК (7 -> 7)")]
    [TestCase(-30, 10, -20, "-30 РК (10 -> -20)")]
    public void ChangeShowsTheDeltaAndBothBalances(int delta, int before, int after, string expected)
    {
        Assert.That(CoinLog.Change(delta, before, after, "РК"), Is.EqualTo(expected));
    }

    [Test]
    public void LineSkipsEmptyParts()
    {
        Assert.That(CoinLog.Line("💸", "перевод", "`A`", null, "", "5 РК"), Is.EqualTo("💸 **перевод** · `A` · 5 РК"));
    }

    [Test]
    public void SplitMessagesBreaksOnlyBetweenLines()
    {
        var lines = Enumerable.Range(0, 100).Select(i => $"line {i:000} " + new string('x', 30)).ToList();
        var messages = CoinLog.SplitMessages("header", lines, 200);

        Assert.That(messages, Has.Count.GreaterThan(1));
        Assert.That(messages, Has.All.Length.LessThanOrEqualTo(200));
        Assert.That(messages[0], Does.StartWith("header\n"));
        Assert.That(messages.Skip(1).Any(m => m.Contains("header")), Is.False);
        Assert.That(string.Join("\n", messages).Split('\n').Skip(1), Is.EqualTo(lines)); // Nothing lost or broken
    }

    [Test]
    public void SplitMessagesKeepsAShortListInOneMessage()
    {
        Assert.That(CoinLog.SplitMessages("header", ["a", "b"], 1900), Is.EqualTo(new[] { "header\na\nb" }));
        Assert.That(CoinLog.SplitMessages("header", [], 1900), Is.EqualTo(new[] { "header" }));
    }

    [Test]
    public void RoundPayoutsMergeShiftAndObjectivesPerPlayer()
    {
        var captain = new NetUserId(Guid.NewGuid());
        var antag = new NetUserId(Guid.NewGuid());
        var payouts = new RoundPayouts();

        payouts.Add(captain, 50, 150, "Капитан", objective: false);
        payouts.Add(antag, 30, 30, null, objective: true);
        payouts.Add(captain, 30, 180, null, objective: true);
        payouts.Add(antag, 0, 30, "Ассистент", objective: false); // Nothing paid: no shift part

        var list = payouts.Take();
        Assert.That(list.Select(p => p.Player), Is.EqualTo(new[] { captain, antag })); // Biggest total first

        var first = list[0].Payout;
        Assert.That((first.Shift, first.Objectives, first.Total, first.Before, first.After, first.Job), Is.EqualTo((50, 30, 80, 100, 180, "Капитан")));

        var second = list[1].Payout;
        Assert.That((second.Shift, second.Objectives, second.Before, second.After, second.Job), Is.EqualTo((0, 30, 0, 30, (string?) null)));

        Assert.That(payouts.Take(), Is.Empty); // Starts over
    }

    [Test]
    public void RoundPayoutsKeepTheFirstBalanceWhicheverIsPaidFirst()
    {
        var player = new NetUserId(Guid.NewGuid());
        var payouts = new RoundPayouts();

        payouts.Add(player, 30, 130, null, objective: true);
        payouts.Add(player, 50, 180, "Ассистент", objective: false, name: "ckey"); // Online by now

        var payout = payouts.Take().Single().Payout;
        Assert.That((payout.Before, payout.After, payout.Job, payout.Name), Is.EqualTo((100, 180, "Ассистент", "ckey")));
    }
}
