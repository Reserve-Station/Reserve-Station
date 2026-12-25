// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using NUnit.Framework.Internal;
using Robust.UnitTesting.Pool;

namespace Content.IntegrationTests.Tests._Reserve.Pooling;

[TestFixture]
public sealed class StalePairDisposeTest
{
    /// <summary>
    /// "await using" disposes a pair after CleanReturnAsync has already put it back in the pool.
    /// By then a parallel test may have borrowed it, and that late dispose must not kill it.
    /// </summary>
    [Test, NonParallelizable]
    public async Task LateDisposeDoesNotKillReborrowedPair()
    {
        var first = await PoolManager.GetServerClient();
        await first.CleanReturnAsync();

        Pair.TestPair second;
        using (new TestExecutionContext.IsolatedContext())
        {
            TestExecutionContext.CurrentContext.CurrentTest = new TestSuite("OtherTest");
            second = await PoolManager.GetServerClient();
        }

        Assert.That(second, Is.SameAs(first));

        await first.DisposeAsync();

        Assert.That(second.State, Is.EqualTo(PairState.InUse));
        Assert.That(second.Server.IsAlive);
        Assert.That(second.Client.IsAlive);

        await second.CleanReturnAsync();
    }
}
