// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Numerics;
using Content.Server.Atmos.Components;
using Content.Server.Guardian;
using Content.Shared.CombatMode;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Standing;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Reserve.Holoparasites;

[TestFixture]
public sealed class ReserveGuardianLightningTargetTest
{
    [Test]
    public async Task RepeatedLightningDoesNotLockTargetOrHitHost()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var ents = server.EntMan;
        EntityUid host = default, spirit = default, target = default;
        await server.WaitAssertion(() =>
        {
            spirit = ents.SpawnEntity("MobHoloparasiteGuardianLightning", map.GridCoords);
            host = ents.SpawnEntity("MobHuman", map.GridCoords.Offset(new Vector2(.4f, 0f)));
            target = ents.SpawnEntity("MobHuman", map.GridCoords.Offset(new Vector2(.75f, 0f)));
            ents.EnsureComponent<PressureImmunityComponent>(host);
            ents.EnsureComponent<PressureImmunityComponent>(target);
            var link = ents.GetComponent<GuardianComponent>(spirit);
            link.Host = host;
            link.GuardianLoose = true;
        });

        var wasStunned = false;
        var stoodUp = false;
        // 9 hits at the guardian's attack rate fit into one stun cooldown.
        for (var hit = 0; hit < 9; hit++)
        {
            await server.WaitPost(() => ents.EventBus.RaiseLocalEvent(spirit, new MeleeHitEvent(new List<EntityUid> { target },
                spirit, spirit, new DamageSpecifier(), null, map.GridCoords)));
            await pair.RunSeconds(1f / 1.8f);
            await server.WaitAssertion(() =>
            {
                wasStunned |= ents.HasComponent<StunnedComponent>(target);
                stoodUp = ents.GetComponent<StandingStateComponent>(target).Standing && !ents.HasComponent<StunnedComponent>(target);
                Assert.That(ents.HasComponent<StunnedComponent>(host), Is.False);
                Assert.That(ents.HasComponent<StunnedComponent>(spirit), Is.False);
            });
        }

        await server.WaitAssertion(() =>
        {
            Assert.That(wasStunned, Is.True);
            Assert.That(stoodUp, Is.True, "The target must be able to stand up while being hit.");
            Assert.That(Shock(target), Is.GreaterThan(30f), "Bolts without a stun must still deal damage.");
            Assert.That(Shock(host), Is.Zero);
        });
        await pair.CleanReturnAsync();

        float Shock(EntityUid uid)
            => ents.GetComponent<DamageableComponent>(uid).Damage.DamageDict.TryGetValue("Shock", out var shock) ? shock.Float() : 0f;
    }

    [TestCase("MobSynth", true)]
    [TestCase("MobIPC", true)]
    [TestCase("WallSolid", false)]
    public async Task LightningDealsDamageToDifferentTargetTypes(string prototype, bool expectShock)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var ents = server.EntMan;
        var combat = server.System<SharedCombatModeSystem>();
        var melee = server.System<SharedMeleeWeaponSystem>();
        EntityUid target = default, host = default;
        float directTotal = 0, directShock = 0, finalTotal = 0, finalShock = 0;
        await server.WaitAssertion(() =>
        {
            host = ents.SpawnEntity("MobHuman", map.GridCoords.Offset(new Vector2(0f, 1f)));
            var spirit = ents.SpawnEntity("MobHoloparasiteGuardianLightning", map.GridCoords);
            target = ents.SpawnEntity(prototype, map.GridCoords.Offset(new Vector2(.75f, 0f)));
            ents.EnsureComponent<PressureImmunityComponent>(host);
            if (expectShock)
                ents.EnsureComponent<PressureImmunityComponent>(target);
            var link = ents.GetComponent<GuardianComponent>(spirit);
            link.Host = host;
            link.GuardianLoose = true;
            combat.SetInCombatMode(spirit, true);
            Assert.That(melee.AttemptLightAttack(spirit, spirit, ents.GetComponent<MeleeWeaponComponent>(spirit), target), Is.True);
            var damage = ents.GetComponent<DamageableComponent>(target).Damage;
            directTotal = damage.GetTotal().Float();
            directShock = damage.DamageDict.TryGetValue("Shock", out var shock) ? shock.Float() : 0f;
            Assert.That(directTotal, Is.GreaterThan(0f));
        });
        await pair.RunTicksSync(20);
        await server.WaitAssertion(() =>
        {
            var damage = ents.GetComponent<DamageableComponent>(target).Damage;
            var total = damage.GetTotal().Float();
            var shock = damage.DamageDict.TryGetValue("Shock", out var value) ? value.Float() : 0f;
            finalTotal = total;
            finalShock = shock;
            if (expectShock)
                Assert.That(shock, Is.GreaterThan(directShock));
            else
            {
                // A solid wall has StructuralMetallic armor: its flat reduction of 10 negates the 5 Structural hit.
                Assert.That(damage.DamageDict.TryGetValue("Structural", out var structural) ? structural.Float() : 0f, Is.EqualTo(0f));
                Assert.That(directShock, Is.GreaterThan(0f));
                Assert.That(total, Is.GreaterThanOrEqualTo(directTotal));
            }
            var hostDamage = ents.GetComponent<DamageableComponent>(host).Damage;
            Assert.That(hostDamage.DamageDict.TryGetValue("Shock", out var hostShock) ? hostShock.Float() : 0f, Is.EqualTo(0f));
        });
        TestContext.WriteLine($"{prototype}: direct total {directTotal}, direct shock {directShock}; after lightning total {finalTotal}, shock {finalShock}");
        await pair.CleanReturnAsync();
    }
}
