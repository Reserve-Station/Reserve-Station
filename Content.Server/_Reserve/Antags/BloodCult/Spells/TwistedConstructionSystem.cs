// Based on wwdpublic (White Dream) Blood Cult
using Content.Server.DoAfter;
using Content.Server.Mind;
using Content.Server.Stack;
using Content.Shared._Reserve.Antags.BloodCult.Spells;
using Content.Shared._Reserve.Antags.BloodCult.TwistedConstruction;
using Content.Shared.DoAfter;
using Content.Shared.Silicons.Borgs.Components;
using Content.Shared.Stacks;
using Robust.Server.Containers;
using Robust.Server.GameObjects;
using Robust.Shared.Containers;

namespace Content.Server._Reserve.Antags.BloodCult.Spells;

public sealed class TwistedConstructionSystem : EntitySystem
{
    [Dependency] private readonly ContainerSystem _container = default!;
    [Dependency] private readonly DoAfterSystem _doAfter = default!;
    [Dependency] private readonly MindSystem _mind = default!;
    [Dependency] private readonly TransformSystem _transform = default!;
    [Dependency] private readonly StackSystem _stack = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<BloodCultTwistedConstructionEvent>(OnTwistedConstruction);
        SubscribeLocalEvent<TwistedConstructionTargetComponent, TwistedConstructionDoAfterEvent>(OnDoAfter);
    }

    private void OnTwistedConstruction(BloodCultTwistedConstructionEvent ev)
    {
        if (ev.Handled || !TryComp(ev.Target, out TwistedConstructionTargetComponent? twistedConstruction))
            return;

        var args = new DoAfterArgs(
            EntityManager,
            ev.Performer,
            twistedConstruction.DoAfterDelay,
            new TwistedConstructionDoAfterEvent(),
            ev.Target);

        if (_doAfter.TryStartDoAfter(args))
            ev.Handled = true;
    }

    private void OnDoAfter(Entity<TwistedConstructionTargetComponent> target, ref TwistedConstructionDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || !Exists(target) || TerminatingOrDeleted(target))
            return;

        args.Handled = true;
        var replacement = Spawn(target.Comp.ReplacementProto, _transform.GetMapCoordinates(target));
        if (TryComp(target, out StackComponent? stack) && TryComp(replacement, out StackComponent? targetStack))
            _stack.SetCount(replacement, stack.Count, targetStack);

        if (_mind.TryGetMind(target, out var mindId, out _))
            _mind.TransferTo(mindId, replacement);

        if (HasComp<BorgChassisComponent>(target) && TryComp<ContainerManagerComponent>(target, out var containerManager))
        {
            foreach (var container in containerManager.Containers.Values)
                _container.EmptyContainer(container, reparent: false);
        }

        RemComp(target, target.Comp);
        QueueDel(target);
    }
}
