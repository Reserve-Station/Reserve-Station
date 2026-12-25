// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Atmos.Components;
using Content.Shared.Bed.Sleep;
using Content.Shared.Stunnable;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Reserve.Sleeping;

[TestFixture]
public sealed class WakeUpStateTest
{
    /// <summary>
    /// Waking up removes Sleeping, Stunned and KnockedDown in one server tick.
    /// The client must not remove the latter two again while applying that state.
    /// </summary>
    [Test]
    public async Task WakingUpDoesNotRemoveComponentsTwiceOnClient()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var (server, client) = (pair.Server, pair.Client);
        var sleeping = server.System<SleepingSystem>();
        var map = await pair.CreateTestMap();
        EntityUid human = default;

        await server.WaitAssertion(() =>
        {
            human = server.EntMan.SpawnEntity("MobHuman", map.MapCoords);
            server.EntMan.RemoveComponent<BarotraumaComponent>(human);
            Assert.That(sleeping.TrySleeping(human), Is.True);
        });
        await pair.RunTicksSync(5);

        var clientHuman = pair.ToClientUid(human);
        Assert.Multiple(() =>
        {
            Assert.That(client.EntMan.HasComponent<SleepingComponent>(clientHuman), Is.True);
            Assert.That(client.EntMan.HasComponent<StunnedComponent>(clientHuman), Is.True);
            Assert.That(client.EntMan.HasComponent<KnockedDownComponent>(clientHuman), Is.True);
        });

        await server.WaitAssertion(() =>
        {
            Assert.That(sleeping.TryWaking(human, force: true), Is.True);
            Assert.That(server.EntMan.HasComponent<StunnedComponent>(human), Is.False);
        });
        await pair.RunTicksSync(5);

        Assert.That(client.EntMan.HasComponent<SleepingComponent>(clientHuman), Is.False);
        Assert.That(client.EntMan.HasComponent<StunnedComponent>(clientHuman), Is.False);

        // Client warnings about double removal fail the test here.
        await pair.CleanReturnAsync();
    }
}
