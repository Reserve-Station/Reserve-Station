// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server._EinsteinEngines.Silicon.Charge;
using Content.Server._EinsteinEngines.Silicon.DeadStartupButton;
using Content.Server.Popups;
using Content.Server.Power.EntitySystems;
using Content.Shared._Reserve.Mobs;
using Content.Shared.Actions;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Movement.Systems;
using Content.Shared.StatusEffectNew;
using Content.Shared.DoAfter;
using Content.Shared.Jittering;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Stunnable;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Reserve.Mobs;

public sealed class IpcSelfRestartSystem : EntitySystem
{
    private static readonly EntProtoId Sparks = "EffectSparks";
    private static readonly EntProtoId RecoverySlowdown = "IpcRestartRecoverySlowdown";
    [Dependency] private readonly SharedActionsSystem _actions = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly DeadStartupButtonSystem _startup = default!;
    [Dependency] private readonly SiliconChargeSystem _silicon = default!;
    [Dependency] private readonly BatterySystem _battery = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfter = default!;
    [Dependency] private readonly SharedMindSystem _mind = default!;
    [Dependency] private readonly SharedStunSystem _stun = default!;
    [Dependency] private readonly SharedJitteringSystem _jitter = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly MovementModStatusSystem _movement = default!;
    [Dependency] private readonly StatusEffectsSystem _status = default!;
    [Dependency] private readonly SharedStaminaSystem _stamina = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<IpcSelfRestartComponent, MapInitEvent>(OnInit);
        SubscribeLocalEvent<IpcSelfRestartComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<IpcSelfRestartComponent, MobStateChangedEvent>(OnStateChanged);
        SubscribeLocalEvent<IpcSelfRestartComponent, MindRemovedMessage>(OnMindRemoved);
        SubscribeLocalEvent<IpcSelfRestartComponent, IpcSelfRestartEvent>(OnRestart);
        SubscribeLocalEvent<IpcSelfRestartComponent, IpcSelfRestartDoAfterEvent>(OnRestartComplete);
    }

    private void OnInit(Entity<IpcSelfRestartComponent> ent, ref MapInitEvent args)
    {
        UpdateAction(ent);
    }

    private void OnShutdown(Entity<IpcSelfRestartComponent> ent, ref ComponentShutdown args)
    {
        CancelRestart(ent);
        RemoveAction(ent);
    }

    private void OnStateChanged(Entity<IpcSelfRestartComponent> ent, ref MobStateChangedEvent args)
    {
        CancelRestart(ent);
        ent.Comp.SpeechFaultUntil = TimeSpan.Zero;
        ent.Comp.NextRecoveryDrain = null;
        if (_mobState.IsDead(ent.Owner))
            _status.TryRemoveStatusEffect(ent.Owner, RecoverySlowdown);
        UpdateAction(ent);
    }

    private void OnMindRemoved(Entity<IpcSelfRestartComponent> ent, ref MindRemovedMessage args)
    {
        CancelRestart(ent);
    }

    private void UpdateAction(Entity<IpcSelfRestartComponent> ent)
    {
        if (_mobState.IsDead(ent.Owner))
        {
            _actions.AddAction(ent.Owner, ref ent.Comp.ActionEntity, ent.Comp.Action, ent.Owner);
            if (ent.Comp.CooldownUntil > _timing.CurTime)
                _actions.SetCooldown(ent.Comp.ActionEntity, ent.Comp.CooldownUntil - ent.Comp.RestartCooldown, ent.Comp.CooldownUntil);
        }
        else
            RemoveAction(ent);
    }

    private void RemoveAction(Entity<IpcSelfRestartComponent> ent)
    {
        if (ent.Comp.ActionEntity is not { } action)
            return;

        ent.Comp.ActionEntity = null;
        _actions.RemoveAction(action);
        QueueDel(action);
    }

    private void CancelRestart(Entity<IpcSelfRestartComponent> ent)
    {
        if (ent.Comp.PendingRestart is not { } pending)
            return;

        ent.Comp.PendingRestart = null;
        ent.Comp.StartingMind = null;
        if (TerminatingOrDeleted(ent.Owner))
            return;

        _doAfter.Cancel(pending);
        _actions.SetEnabled(ent.Comp.ActionEntity, true);
    }

    private bool CanPay(Entity<IpcSelfRestartComponent> ent, out EntityUid batteryUid, out float cost)
    {
        batteryUid = default;
        cost = 0f;
        if (!_startup.CanRestart(ent.Owner))
        {
            _popup.PopupEntity(Loc.GetString("ipc-self-restart-damaged"), ent.Owner, ent.Owner);
            return false;
        }

        // Leave enough charge to avoid immediately going down again.
        if (_silicon.TryGetSiliconBattery(ent.Owner, out var battery, out var uid)
            && battery.MaxCharge > 0f)
        {
            batteryUid = uid.Value;
            cost = battery.MaxCharge * ent.Comp.ChargeFraction;
            if (_battery.GetCharge(batteryUid) - cost > battery.MaxCharge * 0.05f)
                return true;
        }

        _popup.PopupEntity(Loc.GetString("ipc-self-restart-no-charge"), ent.Owner, ent.Owner);
        return false;
    }

    private void OnRestart(Entity<IpcSelfRestartComponent> ent, ref IpcSelfRestartEvent args)
    {
        if (args.Handled || args.Performer != ent.Owner || !_mobState.IsDead(ent.Owner)
            || ent.Comp.PendingRestart != null || ent.Comp.CooldownUntil > _timing.CurTime
            || !CanPay(ent, out _, out _))
            return;

        if (_mind.TryGetMind(ent.Owner, out var mindId, out var mind) && mind.CurrentEntity != ent.Owner)
            return;

        var doAfter = new DoAfterArgs(EntityManager, ent.Owner, ent.Comp.RestartDelay,
            new IpcSelfRestartDoAfterEvent(), ent.Owner)
        {
            RequireCanInteract = false,
            NeedHand = false,
            BreakOnMove = false,
            BreakOnDamage = true,
            MultiplyDelay = false,
            FaceTarget = false,
            CancelDuplicate = false,
        };

        ent.Comp.StartingMind = mindId;
        if (!_doAfter.TryStartDoAfter(doAfter, out var pending))
        {
            ent.Comp.StartingMind = null;
            return;
        }

        ent.Comp.PendingRestart = pending;
        _actions.SetEnabled(ent.Comp.ActionEntity, false);
        args.Handled = true;
    }

    private void OnRestartComplete(EntityUid uid, IpcSelfRestartComponent comp, IpcSelfRestartDoAfterEvent args)
    {
        if (comp.PendingRestart is not { } pending || pending.Index != args.DoAfter.Index)
            return;

        var startingMind = comp.StartingMind;
        comp.PendingRestart = null;
        comp.StartingMind = null;
        _actions.SetEnabled(comp.ActionEntity, true);

        if (args.Handled || args.Cancelled || args.User != uid || !_mobState.IsDead(uid))
            return;

        _mind.TryGetMind(uid, out var mindId, out var mind);
        if (startingMind != mindId || mind != null && mind.CurrentEntity != uid)
            return;

        if (!CanPay((uid, comp), out var batteryUid, out var cost) || !_battery.TryUseCharge(batteryUid, cost))
            return;

        args.Handled = true;
        comp.CooldownUntil = _timing.CurTime + comp.RestartCooldown;
        SpawnAtPosition(Sparks, Transform(uid).Coordinates);
        _mobState.ChangeMobState(uid, MobState.Alive);

        // A successful restart briefly incapacitates the body, even if it is fully repaired.
        _stun.TryUpdateParalyzeDuration(uid, comp.RecoveryStun);
        var recoveryDuration = comp.RecoveryStun + comp.SpeechRecovery;
        _jitter.DoJitter(uid, recoveryDuration, true, amplitude: 60f, frequency: 8f);
        _movement.TryUpdateMovementSpeedModDuration(uid, RecoverySlowdown, recoveryDuration, comp.RecoverySpeedModifier);
        comp.RecoveryEnds = _timing.CurTime + recoveryDuration;
        comp.NextRecoveryDrain = _timing.CurTime + comp.RecoveryStun + TimeSpan.FromSeconds(1);
        comp.SpeechFaultUntil = comp.RecoveryEnds;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<IpcSelfRestartComponent, StaminaComponent>();
        while (query.MoveNext(out var uid, out var restart, out var stamina))
        {
            if (restart.NextRecoveryDrain is not { } next || next > _timing.CurTime)
                continue;

            if (!_mobState.IsAlive(uid) || next > restart.RecoveryEnds)
            {
                restart.NextRecoveryDrain = null;
                continue;
            }

            // Drain 5% of maximum stamina per second during the post-stun recovery.
            _stamina.TakeStaminaDamage(uid, stamina.CritThreshold * restart.RecoveryStaminaFraction,
                stamina, source: uid, visual: false, ignoreResist: true);
            next += TimeSpan.FromSeconds(1);
            restart.NextRecoveryDrain = next <= restart.RecoveryEnds ? next : null;
        }
    }
}
