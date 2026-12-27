using Content.Shared.Examine;
using Content.Shared.Flash;
using Content.Shared.Flash.Components;
using Content.Shared.PowerCell;
using Content.Shared.PowerCell.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgeryExamineTest
{
    [TestCase("MobIPC")]
    [TestCase("MobSynth")]
    public async Task InternalCellChargeIsNotExposedByExamination(string prototype)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var examiner = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var patient = entities.SpawnAttachedTo(prototype, map.GridCoords);
            var examine = entities.System<ExamineSystemShared>();
            var power = entities.System<PowerCellSystem>();
            Assert.That(entities.GetComponent<PowerCellSlotComponent>(patient).ShowChargeInExamine, Is.False);
            Assert.That(power.TryGetBatteryFromSlot(patient, out _), Is.True);
            var charge = Loc.GetString("power-cell-component-examine-details", ("currentCharge", "100"));
            Assert.That(examine.GetExamineText(patient, examiner).ToString(), Does.Not.Contain(charge));
            var flashlight = entities.SpawnAttachedTo("FlashlightLantern", map.GridCoords);
            Assert.That(examine.GetExamineText(flashlight, examiner).ToString(), Does.Contain(charge));
            var cell = entities.SpawnAttachedTo("PowerCellHigh", map.GridCoords);
            Assert.That(examine.GetExamineText(cell, examiner).ToString(), Does.Contain(charge));
        });

        await pair.CleanReturnAsync();
    }

    [TestCase("MobHumanTerminator")]
    [TestCase("MobTerminatorEndoskeleton")]
    public async Task ExterminatorFlashImmunityIsHiddenButStillWorks(string prototype)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var examiner = entities.SpawnAttachedTo("MobHuman", map.GridCoords);
            var subject = entities.SpawnAttachedTo(prototype, map.GridCoords);
            var glasses = entities.SpawnAttachedTo("ClothingEyesGlassesSunglasses", map.GridCoords);
            var examine = entities.System<ExamineSystemShared>();
            Assert.That(entities.GetComponent<FlashImmunityComponent>(subject).Enabled, Is.True);
            var hint = Robust.Shared.Utility.FormattedMessage.FromMarkupOrThrow(Loc.GetString("flash-protection")).ToString();
            Assert.That(examine.GetExamineText(subject, examiner).ToString(), Does.Not.Contain(hint));
            Assert.That(examine.GetExamineText(glasses, examiner).ToString(), Does.Contain(hint));
            var attempt = new FlashAttemptEvent(subject, examiner, null);
            entities.EventBus.RaiseLocalEvent(subject, ref attempt);
            Assert.That(attempt.Cancelled, Is.True);
        });

        await pair.CleanReturnAsync();
    }
}
