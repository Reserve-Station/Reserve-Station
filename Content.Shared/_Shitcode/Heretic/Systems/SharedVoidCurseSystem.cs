// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Common.Religion;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Shitcode.Heretic.Systems;
using Content.Shared._Reserve.Heretic.Systems;
using Content.Shared.Heretic;
using Content.Shared.Mobs.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.Temperature;
using Content.Shared.Temperature.Components;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Heretic.Components;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Reserve.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.Ghoul;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Void;

namespace Content.Shared._Goobstation.Heretic.Systems;

public abstract partial class SharedVoidCurseSystem : EntitySystem // Reserve: Trauma heretic
{
    // Reserve start: Trauma heretic
    [Dependency] private MovementSpeedModifierSystem _modifier = default!;
    [Dependency] private SharedHereticSystem _heretic = default!;
    // Reserve end

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnRemove(Entity<VoidCurseComponent> ent, ref ComponentRemove args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        _modifier.RefreshMovementSpeedModifiers(ent.Owner); // Reserve: Trauma heretic
    }

    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnTemperatureChangeAttempt(Entity<VoidCurseComponent> ent, ref TemperatureChangeAttemptEvent args)
    {
        // no heating up
        if (!args.Cancelled && ent.Comp.Stacks >= ent.Comp.MaxStacks && args.CurrentTemperature > args.LastTemperature)
            args.Cancel();
    }
    // Reserve end

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnRefreshMoveSpeed(Entity<VoidCurseComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        var modifier = 1f - ent.Comp.Stacks * 0.05f; // Reserve: Trauma heretic
        if (TryComp(ent, out TemperatureSpeedComponent? tempSpeed) &&
            // Reserve start: Trauma heretic
            tempSpeed.CurrentSpeedModifier is { } current && current != 0f)
            modifier /= 1.2f * current;
            // Reserve end

        modifier = Math.Clamp(modifier, 0f, 1f);

        args.ModifySpeed(modifier, modifier, true);
    }

    protected void RefreshLifetime(VoidCurseComponent comp)
    {
        comp.Lifetime = comp.MaxLifetime + comp.LifetimeIncreasePerLevel * comp.Stacks;
    }

    public bool DoCurse(EntityUid uid, int stacks = 1, int max = 0) // Reserve: Trauma heretic
    {
        // Reserve start: Trauma heretic
        if (stacks < 1)
            return false;
        // Reserve end

        if (!HasComp<MobStateComponent>(uid))
            return false; // ignore non mobs because holy shit

        if (_heretic.TryGetHereticComponent(uid, out var h, out _) && h.CurrentPath == HereticPath.Void || // Reserve: Trauma heretic
            HasComp<GhoulComponent>(uid))
            return false;

        var ev = new BeforeCastTouchSpellEvent(uid, false);
        RaiseLocalEvent(uid, ev, true); // Reserve: Trauma heretic
        if (ev.Cancelled)
            return false;

        var curse = EnsureComp<VoidCurseComponent>(uid);

        if (max > 0 && curse.Stacks > max)
            return false;

        if (max > 0 && curse.Stacks + stacks > max)
            stacks = Math.Max(0, max - (int) curse.Stacks); // Reserve: Trauma heretic

        curse.Stacks = Math.Clamp(curse.Stacks + stacks, 0, curse.MaxStacks);
        RefreshLifetime(curse);
        Dirty(uid, curse);

        _modifier.RefreshMovementSpeedModifiers(uid);
        return true;
    }
}
