using Content.Server._EinsteinEngines.Language;
using Content.Server._Reserve.InteQ;
using Content.Server.Power.EntitySystems;
using Content.Shared._Reserve.InteQ;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction.Events;
using Content.Shared.PowerCell;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.InteQ;

[TestFixture]
public sealed class InteQEquipmentTest
{
    [Test]
    public async Task ShieldUsesBatteryAndDeactivates()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.ResolveDependency<IEntityManager>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var map = await pair.CreateTestMap();
        var shield = entities.System<InteQEnergyDomeSystem>();
        var cells = entities.System<PowerCellSystem>();
        var battery = entities.System<BatterySystem>();
        var damage = entities.System<DamageableSystem>();

        EntityUid dome = default;
        await server.WaitAssertion(() =>
        {
            var belt = entities.SpawnEntity("ClothingBeltInteQShieldBelt", map.GridCoords);
            var generator = entities.GetComponent<InteQEnergyDomeGeneratorComponent>(belt);
            Assert.That(cells.TryGetBatteryFromSlot(belt, out var cell), Is.True);
            var charge = battery.GetCharge(cell!.Value.AsNullable());
            Assert.That(charge, Is.Positive);
            Assert.That(shield.Toggle((belt, generator)), Is.True);
            var query = entities.EntityQueryEnumerator<InteQEnergyDomeComponent, TransformComponent>();
            while (query.MoveNext(out var uid, out _, out var transform))
            {
                if (transform.ParentUid == belt)
                    dome = uid;
            }
            Assert.That(dome, Is.Not.EqualTo(default(EntityUid)));
            var brute = prototypes.Index<DamageTypePrototype>("Blunt");
            damage.TryChangeDamage(dome, new DamageSpecifier(brute, FixedPoint2.New(10)), true);
            Assert.That(battery.GetCharge(cell.Value.AsNullable()), Is.EqualTo(charge - 80).Within(0.1));
            Assert.That(shield.Toggle((belt, generator)), Is.True);
        });
        await server.WaitRunTicks(2);
        await server.WaitAssertion(() => Assert.That(entities.EntityExists(dome), Is.False));
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ManualTeachesLanguageOnlyOncePerReader()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.ResolveDependency<IEntityManager>();
        var map = await pair.CreateTestMap();
        var hands = entities.System<SharedHandsSystem>();
        var language = entities.System<LanguageSystem>();
        EntityUid reader = default;
        EntityUid manual = default;
        await server.WaitAssertion(() =>
        {
            reader = entities.SpawnEntity("MobHuman", map.GridCoords);
            manual = entities.SpawnEntity("ManualOldFastCodes", map.GridCoords);
            Assert.That(hands.TryPickup(reader, manual), Is.True);
            Assert.That(language.GetSpokenLanguages(reader), Does.Not.Contain(new ProtoId<Content.Shared._EinsteinEngines.Language.LanguagePrototype>("OldFastCodes")));
            entities.EventBus.RaiseLocalEvent(manual, new UseInHandEvent(reader));
        });
        await server.WaitRunTicks(140);
        await server.WaitAssertion(() =>
        {
            var comp = entities.GetComponent<InteQLanguageManualComponent>(manual);
            Assert.That(comp.RemainingUses, Is.EqualTo(1));
            Assert.That(language.GetSpokenLanguages(reader), Does.Contain(new ProtoId<Content.Shared._EinsteinEngines.Language.LanguagePrototype>("OldFastCodes")));
            entities.EventBus.RaiseLocalEvent(manual, new UseInHandEvent(reader));
        });
        await server.WaitRunTicks(140);
        await server.WaitAssertion(() => Assert.That(entities.GetComponent<InteQLanguageManualComponent>(manual).RemainingUses, Is.EqualTo(1)));
        await pair.CleanReturnAsync();
    }
}
