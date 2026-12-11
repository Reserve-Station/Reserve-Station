using Content.Shared.Radio.Components;
using Content.Shared._Reserve.Genetics.Mutations;

namespace Content.Shared._Reserve.Genetics.Abilities;

public sealed partial class RadioMutationSystem : EntitySystem
{
    [Dependency] private readonly MutationSystem _mutation = default!;
    [Dependency] private readonly EntityQuery<RadioMutationComponent> _radioQuery = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<RadioMutationComponent, MutationAddedEvent>(OnAdded);
        SubscribeLocalEvent<RadioMutationComponent, MutationRemovedEvent>(OnRemoved);
    }

    private void OnAdded(Entity<RadioMutationComponent> ent, ref MutationAddedEvent args)
    {
        var mob = args.Target.Owner;

        if (!HasComp<IntrinsicRadioReceiverComponent>(mob))
        {
            AddComp<IntrinsicRadioReceiverComponent>(mob);
            ent.Comp.AddedReceiver = true;
        }

        if (!TryComp<ActiveRadioComponent>(mob, out var active))
        {
            active = AddComp<ActiveRadioComponent>(mob);
            ent.Comp.AddedActive = true;
        }

        if (!TryComp<IntrinsicRadioTransmitterComponent>(mob, out var transmitter))
        {
            transmitter = AddComp<IntrinsicRadioTransmitterComponent>(mob);
            ent.Comp.AddedTransmitter = true;
        }

        foreach (var channel in ent.Comp.Channels)
        {
            if (active.Channels.Add(channel))
                ent.Comp.AddedActiveChannels.Add(channel);

            if (transmitter.Channels.Add(channel))
                ent.Comp.AddedTransmitterChannels.Add(channel);
        }

        Dirty(mob, active);
        Dirty(mob, transmitter);
        Dirty(ent);
    }

    private void OnRemoved(Entity<RadioMutationComponent> ent, ref MutationRemovedEvent args)
    {
        var mob = args.Target.Owner;
        var hasActive = TryComp<ActiveRadioComponent>(mob, out var active);
        var hasTransmitter = TryComp<IntrinsicRadioTransmitterComponent>(mob, out var transmitter);

        Entity<RadioMutationComponent>? otherRadio = null;
        var otherChannels = new HashSet<string>();
        if (_mutation.GetMutatable(mob) is { } mutatable)
        {
            foreach (var mutUid in mutatable.Comp.Mutations.Values)
            {
                if (mutUid == ent.Owner || !_radioQuery.TryComp(mutUid, out var otherComp))
                    continue;

                otherRadio ??= (mutUid, otherComp);
                foreach (var channel in otherComp.Channels)
                {
                    otherChannels.Add(channel);
                }
            }
        }

        if (hasActive && active != null)
        {
            foreach (var channel in ent.Comp.AddedActiveChannels)
            {
                if (otherChannels.Contains(channel))
                    continue;

                active.Channels.Remove(channel);
            }
            Dirty(mob, active);
        }

        if (hasTransmitter && transmitter != null)
        {
            foreach (var channel in ent.Comp.AddedTransmitterChannels)
            {
                if (otherChannels.Contains(channel))
                    continue;

                transmitter.Channels.Remove(channel);
            }
            Dirty(mob, transmitter);
        }

        if (otherRadio is { } fallback)
        {
            var dirtyFallback = false;
            if (ent.Comp.AddedReceiver)
            {
                fallback.Comp.AddedReceiver = true;
                dirtyFallback = true;
            }
            if (ent.Comp.AddedActive)
            {
                fallback.Comp.AddedActive = true;
                dirtyFallback = true;
            }
            if (ent.Comp.AddedTransmitter)
            {
                fallback.Comp.AddedTransmitter = true;
                dirtyFallback = true;
            }
            foreach (var channel in ent.Comp.AddedActiveChannels)
            {
                if (otherChannels.Contains(channel) && !fallback.Comp.AddedActiveChannels.Contains(channel))
                {
                    fallback.Comp.AddedActiveChannels.Add(channel);
                    dirtyFallback = true;
                }
            }
            foreach (var channel in ent.Comp.AddedTransmitterChannels)
            {
                if (otherChannels.Contains(channel) && !fallback.Comp.AddedTransmitterChannels.Contains(channel))
                {
                    fallback.Comp.AddedTransmitterChannels.Add(channel);
                    dirtyFallback = true;
                }
            }
            if (dirtyFallback)
                Dirty(fallback);
        }

        ent.Comp.AddedActiveChannels.Clear();
        ent.Comp.AddedTransmitterChannels.Clear();

        if (ent.Comp.AddedReceiver)
        {
            if (otherRadio == null)
                RemComp<IntrinsicRadioReceiverComponent>(mob);
            ent.Comp.AddedReceiver = false;
        }

        if (ent.Comp.AddedActive)
        {
            if (otherRadio == null && hasActive && active != null && active.Channels.Count == 0)
                RemComp(mob, active);
            ent.Comp.AddedActive = false;
        }

        if (ent.Comp.AddedTransmitter)
        {
            if (otherRadio == null && hasTransmitter && transmitter != null && transmitter.Channels.Count == 0)
                RemComp(mob, transmitter);
            ent.Comp.AddedTransmitter = false;
        }

        Dirty(ent);
    }
}
