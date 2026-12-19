// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Common.ServerCurrency;
using Content.Server._Reserve.ServerCurrency;
using Content.Server.Database;
using Content.Shared._Reserve.LenaApi;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Reserve.ServerCurrency;

/// <summary>
///     Reserve Red - AdminGuard: round-end coins are added up per player and paid once, to the game's own balance
///     when LenaApi is off.
/// </summary>
[TestFixture]
public sealed class RoundCoinsTest
{
    [Test]
    public async Task ShiftPayAndObjectivesArePaidOnce()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Destructive = true });
        var server = pair.Server;

        var cfg = server.ResolveDependency<IConfigurationManager>();
        var db = server.ResolveDependency<IServerDbManager>();
        var currency = server.ResolveDependency<ICommonCurrencyManager>();
        var roundCoins = server.System<RoundCoinsSystem>();

        var player = pair.Player!.UserId;
        await PoolManager.WaitUntil(server, async () => await db.GetPlayerRecordByUserId(player) != null);

        await server.WaitAssertion(() =>
        {
            cfg.SetCVar(LenaApiCVars.ApiIntegration, false);
            var before = currency.GetBalance(player);

            roundCoins.AddShiftPay(player, 50, EntityUid.Invalid); // No mind: no job name
            roundCoins.AddObjectiveReward(player, 30);
            Assert.That(currency.GetBalance(player), Is.EqualTo(before), "Paid before the round end was done");

            roundCoins.PayOut();
            Assert.That(currency.GetBalance(player), Is.EqualTo(before + 80));

            roundCoins.PayOut(); // Nothing left
            Assert.That(currency.GetBalance(player), Is.EqualTo(before + 80));
        });

        await pair.CleanReturnAsync();
    }
}
