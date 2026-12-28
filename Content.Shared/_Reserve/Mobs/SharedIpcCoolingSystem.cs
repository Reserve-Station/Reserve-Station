// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Movement.Systems;

namespace Content.Shared._Reserve.Mobs;

public sealed class SharedIpcCoolingSystem : EntitySystem
{
    public override void Initialize()
    {
        SubscribeLocalEvent<IpcCoolingComponent, RefreshMovementSpeedModifiersEvent>(OnRefreshMovement);
    }

    private void OnRefreshMovement(Entity<IpcCoolingComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        args.ModifySpeed(ent.Comp.SpeedMultiplier, ent.Comp.SpeedMultiplier);
    }
}
