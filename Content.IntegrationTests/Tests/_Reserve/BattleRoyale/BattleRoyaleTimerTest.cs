// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.GameTicking;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._Reserve.BattleRoyale;

[TestFixture]
public sealed class BattleRoyaleTimerTest
{
    [Test]
    public async Task EndedRuleDoesNotEndTheRound()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Dirty = true,
            DummyTicker = false,
            Connected = true,
        });
        var server = pair.Server;
        var ticker = server.System<GameTicker>();
        var timing = server.ResolveDependency<IGameTiming>();

        await server.WaitAssertion(() =>
        {
            Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound));
            Assert.That(ticker.StartGameRule("BattleRoyale"), Is.True);
            ticker.ClearGameRules();
        });

        // The rule counts its survivors 5 seconds after starting.
        await pair.RunTicksSync(timing.TickRate * 6);
        Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound));

        await pair.CleanReturnAsync();
    }
}
