// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Chat.Systems;
using Content.Server._Reserve.IPC; // Reserve edit: IPC assembly and reboot
using Content.Shared._Reserve.Mobs; // Reserve edit: IPC assembly and reboot
using Content.Shared.Mobs;
using Content.Shared.Speech.Muting;

namespace Content.Server.Mobs;

/// <see cref="DeathgaspComponent"/>
public sealed class DeathgaspSystem: EntitySystem
{
    [Dependency] private readonly ChatSystem _chat = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<DeathgaspComponent, MobStateChangedEvent>(OnMobStateChanged);
    }

    private void OnMobStateChanged(EntityUid uid, DeathgaspComponent component, MobStateChangedEvent args)
    {
        // Reserve edit start: IPC assembly and reboot
        // Unactivated chassis are assembled in the dead state; a restart is not a death either.
        if (HasComp<IpcSelfRestartComponent>(uid) &&
            (args.NewMobState != MobState.Dead || HasComp<IPCAssembledBodyComponent>(uid)))
            return;
        // Reserve edit end: IPC assembly and reboot

        // don't deathgasp if they arent going straight from crit to dead
        if (component.NeedsCritical // Goobstation
            // Reserve edit start: Soft Crit port
            && (args.OldMobState is not MobState.SoftCritical and not MobState.HardCritical
                || args.NewMobState != MobState.Dead))
            // Reserve edit end: Soft Crit port
            return;

        Deathgasp(uid, component);
    }

    /// <summary>
    ///     Causes an entity to perform their deathgasp emote, if they have one.
    /// </summary>
    public bool Deathgasp(EntityUid uid, DeathgaspComponent? component = null)
    {
        if (!Resolve(uid, ref component, false))
            return false;

        if (HasComp<MutedComponent>(uid))
            return false;

        _chat.TryEmoteWithChat(uid, component.Prototype, ignoreActionBlocker: true);

        return true;
    }
}
