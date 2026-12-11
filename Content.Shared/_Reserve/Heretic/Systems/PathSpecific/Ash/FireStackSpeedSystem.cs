using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Atmos.Components;
using Content.Shared.Movement.Systems;
using Content.Goobstation.Common.Heretic;
using Content.Shared._Reserve.Heretic.Events;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Ash;

namespace Content.Shared._Reserve.Heretic.Systems.PathSpecific.Ash;

public sealed partial class FireStackSpeedSystem : EntitySystem
{
    [Dependency] private MovementSpeedModifierSystem _mod = default!;

    [SubscribeLocalEvent]
    private void OnRefreshMovespeed(Entity<FireStackSpeedComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        if (!TryComp(ent, out FlammableComponent? flam) || !flam.OnFire || flam.FireStacks <= 0f)
            return;

        var mod = 1f + flam.FireStacks * ent.Comp.FireStackSpeedMultiplier;
        args.ModifySpeed(mod);
    }

    [SubscribeLocalEvent]
    private void OnFireStacksChanged(Entity<FireStackSpeedComponent> ent, ref FireStacksChangedEvent args)
    {
        _mod.RefreshMovementSpeedModifiers(ent.Owner);
    }
}
