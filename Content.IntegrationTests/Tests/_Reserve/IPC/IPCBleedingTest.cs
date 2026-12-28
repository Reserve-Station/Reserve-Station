// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Client._Shitmed.Medical.Surgery.Wounds;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Components;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Components;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Systems;
using Content.Shared.Body.Components;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.IPC;

public sealed class IPCBleedingTest
{
    [Test]
    public async Task IpcPartsDoNotBleedEvenOnDismemberment()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await pair.CreateTestMap();
        var body = server.System<SharedBodySystem>();
        var wounds = server.System<WoundSystem>();

        await server.WaitAssertion(() =>
        {
            var ipc = entities.SpawnAtPosition("MobIPC", map.GridCoords);
            Assert.That(entities.HasComponent<BloodstreamComponent>(ipc), Is.False);
            var parts = body.GetBodyChildren(ipc).ToArray();
            Assert.That(parts, Has.Length.EqualTo(11));

            foreach (var part in parts)
            {
                var woundable = entities.GetComponent<WoundableComponent>(part.Id);
                Assert.That(woundable.CanBleed, Is.False, entities.GetComponent<MetaDataComponent>(part.Id).EntityName);
                Assert.That(wounds.TryInduceWound(part.Id, "Slash", 12, out _), Is.True);
                Assert.That(wounds.GetWoundableWoundsWithComp<BleedInflicterComponent>(part.Id).Any(wound => wound.Comp2.IsBleeding), Is.False);
            }

            var chest = body.GetBodyChildrenOfType(ipc, BodyPartType.Chest).Single().Id;
            var arm = body.GetBodyChildrenOfType(ipc, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            wounds.DestroyWoundable(chest, arm, entities.GetComponent<WoundableComponent>(arm));
            Assert.That(wounds.GetWoundableWoundsWithComp<BleedInflicterComponent>(chest).Any(wound => wound.Comp2.IsBleeding), Is.False);
        });

        await pair.RunTicksSync(75);
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task IpcPartsDoNotDisplayBloodOverlays()
    {
        await using var pair = await PoolManager.GetServerClient();
        var client = pair.Client;
        var prototypes = client.ResolveDependency<IPrototypeManager>();
        var factory = client.ResolveDependency<IComponentFactory>();
        var partNames = new[] { "ChestIPC", "GroinIPC", "HeadIPC", "LeftArmIPC", "RightArmIPC",
            "LeftHandIPC", "RightHandIPC", "LeftLegIPC", "RightLegIPC", "LeftFootIPC", "RightFootIPC" };
        await client.WaitAssertion(() =>
        {
            foreach (var id in partNames)
            {
                var prototype = prototypes.Index<EntityPrototype>(id);
                Assert.That(prototype.TryComp(out WoundableVisualsComponent? visuals, factory), Is.True, id);
                Assert.That(visuals!.BleedingOverlay, Is.Null, id);
            }
        });
        await pair.CleanReturnAsync();
    }
}
