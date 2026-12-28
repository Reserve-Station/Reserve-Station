// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Numerics;
using Content.Server.Body.Systems;
using Content.Server.Construction;
using Content.Server.Ghost.Roles;
using Content.Server.Ghost.Roles.Components;
using Content.Shared.Body.Components;
using Content.Shared.Body.Organ;
using Content.Shared.Body.Part;
using Content.Shared.Examine;
using Content.Shared.Humanoid;
using Content.Shared.Interaction;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Power.Components;
using Content.Shared.Silicons.Borgs.Components;
using Robust.Shared.Containers;
using Robust.Shared.Map;

namespace Content.Server._Reserve.IPC;

public sealed class IPCAssemblySystem : EntitySystem
{
    private const string PartsContainer = "part-container";
    private const string BrainSlot = "posbrain";

    [Dependency] private readonly BodySystem _body = default!;
    [Dependency] private readonly SharedContainerSystem _containers = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly SharedMindSystem _mind = default!;
    [Dependency] private readonly ToggleableGhostRoleSystem _ghostRoles = default!;
    [Dependency] private readonly MetaDataSystem _meta = default!;
    [Dependency] private readonly NamingSystem _naming = default!;
    [Dependency] private readonly IPCAssemblyFrameSystem _frames = default!;

    private static readonly (string Parent, string Slot, string Part)[] Connections =
    [
        ("ChestIPC", "head", "HeadIPC"),
        ("ChestIPC", "groin", "GroinIPC"),
        ("ChestIPC", "left arm", "LeftArmIPC"),
        ("ChestIPC", "right arm", "RightArmIPC"),
        ("GroinIPC", "left leg", "LeftLegIPC"),
        ("GroinIPC", "right leg", "RightLegIPC"),
        ("LeftArmIPC", "left hand", "LeftHandIPC"),
        ("RightArmIPC", "right hand", "RightHandIPC"),
        ("LeftLegIPC", "left foot", "LeftFootIPC"),
        ("RightLegIPC", "right foot", "RightFootIPC"),
    ];

    public override void Initialize()
    {
        SubscribeLocalEvent<IPCAssemblyFrameComponent, ContainerIsInsertingAttemptEvent>(OnPartInsertAttempt);
        SubscribeLocalEvent<IPCAssembledBodyComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<IPCAssembledBodyComponent, AfterConstructionChangeEntityEvent>(OnConstructionFinished);
        SubscribeLocalEvent<IPCAssembledBodyComponent, InteractUsingEvent>(OnInteractUsing);
        SubscribeLocalEvent<IPCAssembledBodyComponent, ExaminedEvent>(OnExamined);
        SubscribeLocalEvent<IPCAssembledBodyComponent, MindAddedMessage>(OnMindAdded);
        SubscribeLocalEvent<IPCAssembledBodyComponent, MobStateChangedEvent>(OnActivated);
    }

    private void OnPartInsertAttempt(Entity<IPCAssemblyFrameComponent> ent, ref ContainerIsInsertingAttemptEvent args)
    {
        if (args.Container.ID != PartsContainer)
            return;

        // Only loose, empty parts can be assembled. Never consume a body or an installed organ.
        if (TryComp<BodyPartComponent>(args.EntityUid, out var part) &&
            (part.Body != null || _body.GetPartOrgans(args.EntityUid, part).Any() ||
             _body.GetPartContainers(args.EntityUid, part).Any(container => container.ContainedEntities.Count > 0) ||
             _mind.TryGetMind(args.EntityUid, out _, out _)))
        {
            args.Cancel();
        }

        if (TryComp<OrganComponent>(args.EntityUid, out var organ) && organ.Body != null)
            args.Cancel();
    }

    private void OnMapInit(Entity<IPCAssembledBodyComponent> ent, ref MapInitEvent args)
    {
        if (!TryComp<MobStateComponent>(ent, out var mobState) || !HasComp<BodyComponent>(ent))
            return;

        _mobState.ChangeMobState(ent, MobState.Dead, mobState);
        RemComp<BatteryComponent>(ent);

        // Construction transfers its contents before initialization; let that path use the real parts.
        if (_body.TryGetRootPart(ent, out _) ||
            (_containers.TryGetContainer(ent, PartsContainer, out var container) && container.ContainedEntities.Count > 0))
            return;

        // A directly spawned chassis must also have valid anatomy, but no free brain or battery.
        var coordinates = new EntityCoordinates(ent, Vector2.Zero);
        var parts = new Dictionary<string, EntityUid>
        {
            ["ChestIPC"] = Spawn("ChestIPC", coordinates),
            ["OrganIPCEyes"] = Spawn("OrganIPCEyes", coordinates),
            ["OrganIPCPump"] = Spawn("OrganIPCPump", coordinates),
        };

        foreach (var connection in Connections)
            parts.Add(connection.Part, Spawn(connection.Part, coordinates));

        AssembleBody(ent, parts);
        _mobState.ChangeMobState(ent, MobState.Dead, mobState);
    }

    private void OnConstructionFinished(Entity<IPCAssembledBodyComponent> ent, ref AfterConstructionChangeEntityEvent args)
    {
        if (args.Graph != "IPCAssembly" || args.CurrentNode != "body" ||
            !_containers.TryGetContainer(ent, PartsContainer, out var container))
            return;

        var parts = new Dictionary<string, EntityUid>();
        foreach (var item in container.ContainedEntities)
        {
            if (MetaData(item).EntityPrototype is {} proto)
                parts.TryAdd(proto.ID, item);
        }

        if (AssembleBody(ent, parts) && !_frames.InstallBattery(ent, container))
            Log.Error("Failed to install IPC assembly battery.");
        ReleaseRemaining(container);
        _mobState.ChangeMobState(ent, MobState.Dead);
    }

    private bool AssembleBody(EntityUid ent, Dictionary<string, EntityUid> parts)
    {
        // Use the provided parts and organs, preserving their condition.
        if (!parts.TryGetValue("ChestIPC", out var chest) ||
            !parts.TryGetValue("HeadIPC", out var head) ||
            !parts.TryGetValue("OrganIPCEyes", out var eyes) ||
            !parts.TryGetValue("OrganIPCPump", out var pump) ||
            Connections.Any(connection => !parts.ContainsKey(connection.Part)) ||
            !_body.AttachPartToRoot(ent, chest))
        {
            Log.Error("IPC assembly finished without all required body parts.");
            return false;
        }

        foreach (var (parent, slot, part) in Connections)
        {
            var child = parts[part];
            var childPart = Comp<BodyPartComponent>(child);
            if (!_body.TryCreatePartSlotAndAttach(parts[parent], slot, child, childPart.PartType, childPart.Symmetry))
                Log.Error($"Failed to attach IPC assembly part {part}.");
        }

        if (!_body.InsertOrgan(head, eyes, "eyes") || !_body.InsertOrgan(chest, pump, "pump"))
            Log.Error("Failed to install IPC assembly organs.");

        _body.TryCreateOrganSlot(chest, BrainSlot, out _);
        return true;
    }

    private void ReleaseRemaining(BaseContainer container)
    {
        foreach (var item in container.ContainedEntities.ToArray())
            _containers.Remove(item, container);
    }

    private void OnExamined(Entity<IPCAssembledBodyComponent> ent, ref ExaminedEvent args)
    {
        if (!_body.TryGetBodyOrganEntityComps<BorgBrainComponent>((ent.Owner, null), out _))
            args.PushMarkup(Loc.GetString("ipc-assembly-brain"));
        else if (!_mind.TryGetMind(ent, out _, out _))
            args.PushMarkup(Loc.GetString("ipc-assembly-brain-searching"));
    }

    private void OnInteractUsing(Entity<IPCAssembledBodyComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || !_mobState.IsDead(ent) ||
            !HasComp<BorgBrainComponent>(args.Used) ||
            !TryComp<OrganComponent>(args.Used, out var organ) ||
            organ.SlotId != BrainSlot ||
            !_body.TryGetRootPart(ent, out var chest) ||
            _body.TryGetBodyOrganEntityComps<BorgBrainComponent>((ent.Owner, null), out _))
            return;

        args.Handled = true;
        if (!_body.InsertOrgan(chest.Value.Owner, args.Used, BrainSlot, organ: organ))
            return;

        // Preserve the usual positronic ghost role when the brain does not yet have a mind.
        if (!_mind.TryGetMind(ent, out _, out _)
            && !HasComp<GhostTakeoverAvailableComponent>(args.Used)
            && TryComp<ToggleableGhostRoleComponent>(args.Used, out var ghostRole))
            _ghostRoles.TryActivate(args.Used, ghostRole, args.User);
    }

    private void OnActivated(Entity<IPCAssembledBodyComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Alive || ent.Comp.Activated ||
            !_body.TryGetBodyOrganEntityComps<BorgBrainComponent>((ent.Owner, null), out _))
            return;

        // Use the ordinary IPC species naming datasets, only on the first successful activation.
        ent.Comp.Activated = true;
        _meta.SetEntityName(ent, _naming.GetName("IPC"));
        _meta.SetEntityDescription(ent, Loc.GetString("ipc-assembly-activated-description"));
        FinishActivation(ent);
    }

    private void OnMindAdded(Entity<IPCAssembledBodyComponent> ent, ref MindAddedMessage args)
    {
        if (ent.Comp.Activated)
            FinishActivation(ent);
    }

    private void FinishActivation(Entity<IPCAssembledBodyComponent> ent)
    {
        if (!_mind.TryGetMind(ent, out var mindId, out var mind))
            return;

        mind.CharacterName = Name(ent);
        Dirty(mindId, mind);
        RemCompDeferred<IPCAssembledBodyComponent>(ent);
    }
}
