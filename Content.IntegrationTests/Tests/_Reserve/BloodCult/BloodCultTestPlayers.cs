// SPDX-License-Identifier: AGPL-3.0-or-later
using System.Linq;
using System.Threading;
using Content.Server.Database;
using Robust.Shared.Player;
using Robust.UnitTesting;

namespace Content.IntegrationTests.Tests._Reserve.BloodCult;

internal static class BloodCultTestPlayers
{
    public static async Task<ICommonSession[]> AddBloodCultTestPlayers(
        this RobustIntegrationTest.ServerIntegrationInstance server, int count)
    {
        var sessions = await server.AddDummySessions(count);
        Task load = Task.CompletedTask;
        await server.WaitPost(() =>
        {
            var database = server.ResolveDependency<UserDbDataManager>();
            load = Task.WhenAll(sessions.Select(database.WaitLoadComplete));
        });

        // Finish the dummy login before assigning a test mind or disconnecting.
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        while (!load.IsCompleted)
        {
            timeout.Token.ThrowIfCancellationRequested();
            await server.WaitRunTicks(5);
        }

        await load;
        await server.WaitRunTicks(5);
        return sessions;
    }
}
