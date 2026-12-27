using System.Linq;
using System.Reflection;
using Content.Client._Shitmed.Medical.Surgery;
using Content.IntegrationTests.Tests.Interaction;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._Shitmed.Medical.Surgery.Steps.Parts;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Robust.Client.Timing;
using Robust.Shared.GameObjects;
using Robust.Shared.Containers;
using System.Collections.Generic;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using ClientSurgerySystem = Content.Client._Shitmed.Medical.Surgery.SurgerySystem;
using ServerSurgerySystem = Content.Server._Shitmed.Medical.Surgery.SurgerySystem;

namespace Content.IntegrationTests.Tests._Reserve.Medical;

[TestFixture]
public sealed class SurgeryIncisionUiTest : InteractionTest
{
    protected override string PlayerPrototype => "MobHuman";

    [Test]
    public async Task EarlyRefreshWaitsForAuthoritativeIncisionState()
    {
        await SpawnTarget("MobHuman");
        var patient = STarget!.Value;
        var surgeryId = new EntProtoId("SurgeryOpenIncision");
        var part = default(EntityUid);
        var netPart = default(NetEntity);
        var changedAt = default(GameTick);
        await Server.WaitAssertion(() =>
        {
            part = SEntMan.System<SharedBodySystem>().GetBodyChildrenOfType(patient, BodyPartType.Chest).Single().Id;
            netPart = SEntMan.GetNetEntity(part);
            SUiSys.OpenUi(patient, SurgeryUIKey.Key, SPlayer);
            SUiSys.SetUiState(patient, SurgeryUIKey.Key, new SurgeryBuiState(new() { [netPart] = [surgeryId] }));
            // Isolate the explicit refresh from the unrelated once-per-second choices update.
            typeof(ServerSurgerySystem).GetField("_nextUiRefresh", BindingFlags.Instance | BindingFlags.NonPublic)!
                .SetValue(SEntMan.System<ServerSurgerySystem>(), STiming.CurTime + TimeSpan.FromSeconds(2));
        });
        await RunTicks(15);
        Assert.That(TryGetBui(SurgeryUIKey.Key, out var opened), Is.True);
        Assert.That(opened, Is.TypeOf<SurgeryBui>());
        var bui = (SurgeryBui) opened!;
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var pressed = typeof(SurgeryBui).GetMethod("OnSurgeryPressed", flags)!;
        var receive = typeof(SurgeryBui).GetMethod("ReceiveMessage", flags)!;
        var windowField = typeof(SurgeryBui).GetField("_window", flags)!;
        var timing = Client.ResolveDependency<IClientGameTiming>();

        await Server.WaitPost(() => changedAt = Server.ResolveDependency<IGameTiming>().CurTick + 6u);
        await Client.WaitAssertion(() =>
        {
            var singleton = CEntMan.System<ClientSurgerySystem>().GetSingleton(surgeryId)!.Value;
            var surgery = new Entity<SurgeryComponent>(singleton, CEntMan.GetComponent<SurgeryComponent>(singleton));
            pressed.Invoke(bui, [surgery, netPart, surgeryId]);
            AssertSecondStepDisabled(true);
            Assert.That(timing.LastRealTick, Is.LessThan(changedAt));
            receive.Invoke(bui, [new SurgeryBuiRefreshMessage(changedAt)]);
            AssertSecondStepDisabled(true);
        });

        await Server.WaitPost(() => SEntMan.EnsureComponent<IncisionOpenComponent>(part));
        await RunTicks(15);
        await Client.WaitAssertion(() =>
        {
            Assert.That(CEntMan.HasComponent<IncisionOpenComponent>(CEntMan.GetEntity(netPart)), Is.True);
            AssertSecondStepDisabled(false);
        });

        void AssertSecondStepDisabled(bool disabled)
        {
            var window = (SurgeryWindow) windowField.GetValue(bui)!;
            var steps = window.Steps.Children.OfType<SurgeryStepButton>().ToArray();
            Assert.That(steps, Has.Length.EqualTo(2));
            Assert.That(steps[1].Button.Disabled, Is.EqualTo(disabled));
        }
    }

    [Test]
    public async Task SelectedLimbDisappearsFromMenuWhenDetachedAndReturnsAfterReattachment()
    {
        await SpawnTarget("MobHuman");
        var patient = STarget!.Value;
        EntityUid part = default;
        NetEntity netPart = default;
        BaseContainer slot = null;
        await Server.WaitAssertion(() =>
        {
            part = SEntMan.System<SharedBodySystem>().GetBodyChildrenOfType(patient, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            netPart = SEntMan.GetNetEntity(part);
            Assert.That(SEntMan.System<SharedContainerSystem>().TryGetContainingContainer(part, out slot), Is.True);
            SUiSys.OpenUi(patient, SurgeryUIKey.Key, SPlayer);
        });
        await RunTicks(75);
        Assert.That(TryGetBui(SurgeryUIKey.Key, out var opened), Is.True);
        Assert.That(opened, Is.TypeOf<SurgeryBui>());
        var ui = (SurgeryBui) opened!;
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var selected = typeof(SurgeryBui).GetField("_part", flags)!;
        var press = typeof(SurgeryBui).GetMethod("OnPartPressed", flags)!;
        await Client.WaitAssertion(() =>
        {
            press.Invoke(ui, [netPart, new List<EntProtoId> { "SurgeryOpenIncision" }]);
            Assert.That(selected.GetValue(ui), Is.EqualTo(CEntMan.GetEntity(netPart)));
        });
        await Server.WaitAssertion(() =>
            Assert.That(SEntMan.System<SharedContainerSystem>().Remove(part, slot!, force: true), Is.True));
        await RunTicks(75);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SUiSys.TryGetUiState<SurgeryBuiState>(patient, SurgeryUIKey.Key, out var state), Is.True);
            Assert.That(state!.Choices.ContainsKey(netPart), Is.False);
        });
        await Client.WaitAssertion(() => Assert.That(selected.GetValue(ui), Is.Null));

        await Server.WaitAssertion(() =>
            Assert.That(SEntMan.System<SharedContainerSystem>().Insert(part, slot!), Is.True));
        await RunTicks(75);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SUiSys.TryGetUiState<SurgeryBuiState>(patient, SurgeryUIKey.Key, out var state), Is.True);
            Assert.That(state!.Choices.ContainsKey(netPart), Is.True);
        });
        await Client.WaitAssertion(() =>
        {
            press.Invoke(ui, [netPart, new List<EntProtoId> { "SurgeryOpenIncision" }]);
            Assert.That(selected.GetValue(ui), Is.EqualTo(CEntMan.GetEntity(netPart)));
        });
    }

    [Test]
    public async Task TendCauteryDoesNotLeaveSkinRetractedForNextIncision()
    {
        await SpawnTarget("MobHuman");
        await Server.WaitAssertion(() =>
        {
            var patient = STarget!.Value;
            var part = SEntMan.System<SharedBodySystem>().GetBodyChildrenOfType(patient, BodyPartType.Chest).Single().Id;
            var surgery = SEntMan.System<ServerSurgerySystem>();
            var open = surgery.GetSingleton("SurgeryOpenIncision")!.Value;
            var tend = surgery.GetSingleton("SurgeryTendWoundsBrute")!.Value;

            Step(open, "SurgeryStepOpenIncisionScalpel", "Scalpel");
            Step(open, "SurgeryStepRetractSkin", "Retractor");
            Assert.That(SEntMan.HasComponent<SkinRetractedComponent>(part), Is.True);
            Step(tend, "SurgeryStepSealTendWound", "Cautery");
            Assert.That(SEntMan.HasComponent<IncisionOpenComponent>(part), Is.False);
            Assert.That(SEntMan.HasComponent<SkinRetractedComponent>(part), Is.False,
                "A closed incision cannot keep the previous retraction.");
            Step(open, "SurgeryStepOpenIncisionScalpel", "Scalpel");
            Assert.That(surgery.GetNextStep(patient, part, open, SPlayer)?.Step, Is.EqualTo(1));

            void Step(EntityUid operation, EntProtoId prototype, string toolId)
            {
                var step = surgery.GetSingleton(prototype)!.Value;
                var tool = SEntMan.SpawnAtPosition(toolId, SEntMan.GetComponent<TransformComponent>(SPlayer).Coordinates);
                var ev = new SurgeryStepEvent(SPlayer, patient, part, tool, operation, step, false);
                SEntMan.EventBus.RaiseLocalEvent(step, ref ev);
            }
        });
    }
}
