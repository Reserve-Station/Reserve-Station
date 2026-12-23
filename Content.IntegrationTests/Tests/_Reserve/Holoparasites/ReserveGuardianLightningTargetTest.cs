// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Server.Atmos.Components;
using Content.Server.Guardian;
using Content.Shared.CombatMode;
using Content.Shared.Damage.Components;
using Content.Shared.Weapons.Melee;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Reserve.Holoparasites;

[TestFixture]
public sealed class ReserveGuardianLightningTargetTest
{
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
