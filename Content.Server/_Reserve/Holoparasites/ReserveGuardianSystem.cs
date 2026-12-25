// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Guardian;
using Content.Server.Popups;
using Content.Shared._Reserve.Holoparasites;
using Content.Shared.Actions;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.Holoparasites;

public sealed class ReserveGuardianSystem : EntitySystem
{
    private static readonly EntProtoId PermissionAction = "ActionReserveHoloparasitePermission";

    [Dependency] private readonly GuardianSystem _guardians = default!;
    [Dependency] private readonly SharedContainerSystem _containers = default!;
    [Dependency] private readonly SharedActionsSystem _actions = default!;
    [Dependency] private readonly PopupSystem _popup = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<ReserveGuardianComponent, ReserveGuardianManifestEvent>(OnManifest);
        SubscribeLocalEvent<ReserveGuardianComponent, GuardianLinkedToHostEvent>(OnLinked);
        SubscribeLocalEvent<ReserveGuardianComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<GuardianHostComponent, ReserveGuardianPermissionEvent>(OnPermission);
        SubscribeLocalEvent<ReserveGuardianComponent, GuardianUnlinkedFromHostEvent>(OnUnlinked);
    }

    private void OnLinked(Entity<ReserveGuardianComponent> ent, ref GuardianLinkedToHostEvent args)
    {
        if (!TryComp<GuardianComponent>(ent.Owner, out var link) || link.Host != args.Host ||
            !TryComp<GuardianHostComponent>(args.Host, out var hosting) || hosting.HostedGuardian != ent.Owner)
            return;

        if (ent.Comp.PermissionHost == args.Host && ent.Comp.PermissionAction is { } existing &&
            !TerminatingOrDeleted(existing))
            return;

        ClearPermissionAction(ent.Comp);
        ent.Comp.PermissionHost = args.Host;
        _actions.AddAction(args.Host, ref ent.Comp.PermissionAction, PermissionAction);
        _actions.SetToggled(ent.Comp.PermissionAction, !ent.Comp.AllowSelfManifest);
    }

    private void OnShutdown(Entity<ReserveGuardianComponent> ent, ref ComponentShutdown args)
        => ClearPermissionAction(ent.Comp);

    private void OnUnlinked(Entity<ReserveGuardianComponent> ent, ref GuardianUnlinkedFromHostEvent args)
    {
        if (ent.Comp.PermissionHost == args.Host)
            ClearPermissionAction(ent.Comp);
    }

    private void ClearPermissionAction(ReserveGuardianComponent reserve)
    {
        if (reserve.PermissionAction is { } action && !TerminatingOrDeleted(action))
        {
            _actions.RemoveAction(action);
            QueueDel(action);
        }

        reserve.PermissionAction = null;
        reserve.PermissionHost = null;
    }

    private void OnPermission(Entity<GuardianHostComponent> ent, ref ReserveGuardianPermissionEvent args)
    {
        if (args.Handled || ent.Comp.HostedGuardian is not { } guardian ||
            !TryComp<ReserveGuardianComponent>(guardian, out var reserve) ||
            !TryComp<GuardianComponent>(guardian, out var link) || link.Host != ent.Owner ||
            reserve.PermissionHost != ent.Owner)
            return;

        reserve.AllowSelfManifest = !reserve.AllowSelfManifest;
        _actions.SetToggled(reserve.PermissionAction, !reserve.AllowSelfManifest);

        var hostMessage = reserve.AllowSelfManifest
            ? "reserve-guardian-permission-host-allowed"
            : "reserve-guardian-permission-host-blocked";
        var guardianMessage = reserve.AllowSelfManifest
            ? "reserve-guardian-permission-guardian-allowed"
            : "reserve-guardian-permission-guardian-blocked";
        _popup.PopupEntity(Loc.GetString(hostMessage), ent.Owner, ent.Owner);
        _popup.PopupEntity(Loc.GetString(guardianMessage), guardian, guardian);
        args.Handled = true;
    }

    private void OnManifest(Entity<ReserveGuardianComponent> ent, ref ReserveGuardianManifestEvent args)
    {
        if (args.Handled || !TryComp<GuardianComponent>(ent.Owner, out var link) ||
            link.Host is not { } host || !TryComp<GuardianHostComponent>(host, out var hosting) ||
            hosting.HostedGuardian != ent.Owner)
            return;

        // Only independent release is restricted. Returning is always allowed.
        if (!link.GuardianLoose && !ent.Comp.AllowSelfManifest)
        {
            _popup.PopupEntity(Loc.GetString("reserve-guardian-permission-denied"), ent.Owner, ent.Owner);
            args.Handled = true;
            return;
        }

        // A host can recall a guardian anywhere, but cannot release it into a container.
        if (!link.GuardianLoose && _containers.IsEntityInContainer(host))
        {
            _popup.PopupEntity(Loc.GetString("guardian-inside-container"), ent.Owner, ent.Owner);
            args.Handled = true;
            return;
        }

        _guardians.ToggleGuardian(host, hosting);
        args.Handled = true;
    }
}
