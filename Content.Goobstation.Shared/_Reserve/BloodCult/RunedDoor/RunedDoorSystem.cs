// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Doors;
using Content.Shared.Prying.Components;
using Content.Goobstation.Shared._Reserve.Repulse;

namespace Content.Goobstation.Shared._Reserve.BloodCult.RunedDoor;

public sealed partial class RunedDoorSystem : EntitySystem
{
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private RepulseSystem _repulse = default!;

    [SubscribeLocalEvent]
    private void OnBeforeDoorOpened(EntityUid uid, RunedDoorComponent component, BeforeDoorOpenedEvent args)
    {
        Entity<RunedDoorComponent> door = (uid, component);
        if (args.User is not { } user)
            return;

        if (_cult.IsCultist(user))
            return;

        args.Cancel();
        Repulse(door, user);
    }

    [SubscribeLocalEvent]
    private void OnBeforeDoorClosed(EntityUid uid, RunedDoorComponent component, BeforeDoorClosedEvent args)
    {
        Entity<RunedDoorComponent> door = (uid, component);
        if (args.User is not { } user)
            return;

        if (_cult.IsCultist(user))
            return;

        args.Cancel();
        Repulse(door, user);
    }

    [SubscribeLocalEvent]
    private void OnBeforePry(Entity<RunedDoorComponent> door, ref BeforePryEvent args)
    {
        args.Cancelled = true;
    }

    [SubscribeLocalEvent]
    private void OnRepulseAttempt(Entity<RunedDoorComponent> door, ref RepulseAttemptEvent args)
    {
        if (_cult.IsCultist(args.Target))
            args.Cancelled = true;
    }

    private void Repulse(Entity<RunedDoorComponent, RepulseComponent?> door, EntityUid target)
    {
        if (!Resolve(door, ref door.Comp2))
            return;

        _repulse.TryRepulse((door, door.Comp2), target);
    }
}
