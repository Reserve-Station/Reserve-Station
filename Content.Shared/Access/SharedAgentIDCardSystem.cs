// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Access.Components; // Reserve: Agent ID UI (#39769)
using Content.Shared.Lock;
using Content.Shared.Roles.Jobs; // Reserve: Agent ID UI (#39769)
using Content.Shared.StatusIcon;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared.Access.Systems
{
    public abstract class SharedAgentIdCardSystem : EntitySystem
    {
        // Reserve start: Agent ID UI prediction (#39769)
        [Dependency] private readonly SharedIdCardSystem _card = default!;
        [Dependency] private readonly SharedJobSystem _job = default!;
        [Dependency] private readonly LockSystem _lock = default!;
        [Dependency] protected readonly IPrototypeManager ProtoMan = default!;

        public override void Initialize()
        {
            base.Initialize();

            SubscribeLocalEvent<AgentIDCardComponent, AgentIDCardNameChangedMessage>(OnNameChanged);
            SubscribeLocalEvent<AgentIDCardComponent, AgentIDCardJobChangedMessage>(OnJobChanged);
            SubscribeLocalEvent<AgentIDCardComponent, AgentIDCardJobIconChangedMessage>(OnJobIconChanged);
        }

        private void OnNameChanged(Entity<AgentIDCardComponent> ent, ref AgentIDCardNameChangedMessage args)
        {
            if (_lock.IsLocked(ent.Owner) || !_card.TryChangeFullName(ent, args.Name))
                return;

            UpdateUi(ent);
        }

        private void OnJobChanged(Entity<AgentIDCardComponent> ent, ref AgentIDCardJobChangedMessage args)
        {
            if (_lock.IsLocked(ent.Owner) || !_card.TryChangeJobTitle(ent, args.Job))
                return;

            UpdateUi(ent);
        }

        private void OnJobIconChanged(Entity<AgentIDCardComponent> ent, ref AgentIDCardJobIconChangedMessage args)
        {
            if (_lock.IsLocked(ent.Owner) ||
                !IsJobIconAllowed(ent.Comp, args.JobIconId) ||
                !ProtoMan.Resolve(args.JobIconId, out var jobIcon) ||
                !_card.TryChangeJobIcon(ent, jobIcon))
                return;

            if (_job.TryGetJobFromIcon(jobIcon.ID, out var job))
                _card.TryChangeJobDepartment(ent, job);

            UpdateUi(ent);
        }

        private bool IsJobIconAllowed(AgentIDCardComponent comp, ProtoId<JobIconPrototype> iconId)
        {
            foreach (var groupId in comp.IconGroups)
            {
                if (ProtoMan.TryIndex(groupId, out var group) && group.Icons.Contains(iconId))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Update the agent id UI with new component info.
        /// </summary>
        public virtual void UpdateUi(EntityUid entity)
        {
            // Overridden on client
        }
        // Reserve end
    }

    /// <summary>
    /// Key representing which <see cref="PlayerBoundUserInterface"/> is currently open.
    /// Useful when there are multiple UI for an object. Here it's future-proofing only.
    /// </summary>
    [Serializable, NetSerializable]
    public enum AgentIDCardUiKey : byte
    {
        Key,
    }

    // Reserve: AgentIDCardBoundUserInterfaceState removed in favor of component state (#39769)

    // DeltaV - Add number change message
    [Serializable, NetSerializable]
    public sealed class AgentIDCardNumberChangedMessage : BoundUserInterfaceMessage
    {
        public uint Number { get; }

        public AgentIDCardNumberChangedMessage(uint number)
        {
            Number = number;
        }
    }

    [Serializable, NetSerializable]
    public sealed class AgentIDCardNameChangedMessage : BoundUserInterfaceMessage
    {
        public string Name { get; }

        public AgentIDCardNameChangedMessage(string name)
        {
            Name = name;
        }
    }

    [Serializable, NetSerializable]
    public sealed class AgentIDCardJobChangedMessage : BoundUserInterfaceMessage
    {
        public string Job { get; }

        public AgentIDCardJobChangedMessage(string job)
        {
            Job = job;
        }
    }

    [Serializable, NetSerializable]
    public sealed class AgentIDCardJobIconChangedMessage : BoundUserInterfaceMessage
    {
        public ProtoId<JobIconPrototype> JobIconId { get; }

        public AgentIDCardJobIconChangedMessage(ProtoId<JobIconPrototype> jobIconId)
        {
            JobIconId = jobIconId;
        }
    }
}