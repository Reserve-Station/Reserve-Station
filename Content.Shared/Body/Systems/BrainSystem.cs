// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Common.Body;
using Content.Shared._Shitmed.Body.Organ;
using Content.Shared._Reserve.Mobs; // Reserve edit: IPC assembly and reboot
using Content.Shared.Body.Components;
using Content.Shared.Body.Events;
using Content.Shared.Body.Organ; // Reserve edit: IPC assembly and reboot
using Content.Shared.Silicons.Borgs.Components; // Reserve edit: IPC assembly and reboot
using Content.Shared.Ghost;
using Content.Shared.Holopad;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs.Components;
using Content.Shared.Pointing;

namespace Content.Shared.Body.Systems
{
    public sealed class BrainSystem : EntitySystem
    {
        [Dependency] private readonly SharedMindSystem _mindSystem = default!;
        [Dependency] private readonly SharedBodySystem _bodySystem = default!; // Shitmed Change
        public override void Initialize()
        {
            base.Initialize();

            SubscribeLocalEvent<BrainComponent, OrganAddedToBodyEvent>(HandleAddition);
        // Shitmed Change Start
            SubscribeLocalEvent<BrainComponent, OrganRemovedFromBodyEvent>(HandleRemoval);
            SubscribeLocalEvent<BrainComponent, PointAttemptEvent>(OnPointAttempt);
            SubscribeLocalEvent<BrainComponent, MindAddedMessage>(OnIpcBrainMindAdded); // Reserve edit: IPC assembly and reboot
        }

        private void HandleRemoval(EntityUid uid, BrainComponent brain, ref OrganRemovedFromBodyEvent args)
        {
            if (TerminatingOrDeleted(uid)
                || TerminatingOrDeleted(args.OldBody))
                return;

            // goob start
            var remEv = new BeforeBrainRemovedEvent();
            RaiseLocalEvent(args.OldBody, ref remEv);

            if (remEv.Blocked)
                return;

            // goob end

            brain.Active = false;
            if (!CheckOtherBrains(args.OldBody))
            {
                // Prevents revival, should kill the user within a given timespan too.
                EnsureComp<DebrainedComponent>(args.OldBody);
                HandleMind(uid, args.OldBody);
            }
        }

        private void HandleAddition(EntityUid uid, BrainComponent brain, ref OrganAddedToBodyEvent args)
        {
            if (TerminatingOrDeleted(uid)
                || TerminatingOrDeleted(args.Body))
                return;

            // goob start
            var addEv = new BeforeBrainAddedEvent();
            RaiseLocalEvent(args.Body, ref addEv);

            if (addEv.Blocked)
                return;

            // goob end

            // Reserve edit: IPC assembly and reboot - the newly inserted IPC brain is not another brain.
            if (!CheckOtherBrains(args.Body, HasComp<IpcSelfRestartComponent>(args.Body) ? uid : null))
            {
                RemComp<DebrainedComponent>(args.Body);
                HandleMind(args.Body, uid, brain);
            }
        }


        // Reserve edit start: IPC assembly and reboot
        // A ghost may accept the role after the positronic brain has already been installed.
        private void OnIpcBrainMindAdded(Entity<BrainComponent> brain, ref MindAddedMessage args)
        {
            if (!HasComp<BorgBrainComponent>(brain)
                || !TryComp<OrganComponent>(brain, out var organ)
                || organ.Body is not { } body
                || !HasComp<IpcSelfRestartComponent>(body)
                || _mindSystem.TryGetMind(body, out _, out _)
                || CheckOtherBrains(body, brain.Owner))
                return;

            RemComp<DebrainedComponent>(body);
            HandleMind(body, brain.Owner, brain.Comp);
        }
        // Reserve edit end: IPC assembly and reboot

        private void HandleMind(EntityUid newEntity, EntityUid oldEntity, BrainComponent? brain = null)
        {
            if (TerminatingOrDeleted(newEntity) || TerminatingOrDeleted(oldEntity))
                return;

            EnsureComp<MindContainerComponent>(newEntity);
            EnsureComp<MindContainerComponent>(oldEntity);

            var ghostOnMove = EnsureComp<GhostOnMoveComponent>(newEntity);
            ghostOnMove.MustBeDead = HasComp<MobStateComponent>(newEntity); // Don't ghost living players out of their bodies.

            if (!_mindSystem.TryGetMind(oldEntity, out var mindId, out var mind))
                return;

            _mindSystem.TransferTo(mindId, newEntity, mind: mind);
            if (brain != null)
                brain.Active = true;
        }

        private bool CheckOtherBrains(EntityUid entity, EntityUid? excludedBrain = null) // Reserve edit: IPC assembly and reboot
        {
            var hasOtherBrains = false;
            if (TryComp<BodyComponent>(entity, out var body))
            {
                if (TryComp<BrainComponent>(entity, out var bodyBrain))
                    hasOtherBrains = true;
                else
                {
                    foreach (var (organ, _) in _bodySystem.GetBodyOrgans(entity, body))
                    {
                        if (organ != excludedBrain && TryComp<BrainComponent>(organ, out var brain) && brain.Active) // Reserve edit: IPC assembly and reboot
                        {
                            hasOtherBrains = true;
                            break;
                        }
                    }
                }
            }

            return hasOtherBrains;
        }

        // Shitmed Change End
        private void OnPointAttempt(Entity<BrainComponent> ent, ref PointAttemptEvent args)
        {
            if (!HasComp<HolopadUserComponent>(ent)) // Goobstation.
                args.Cancel();
        }
    }
}
