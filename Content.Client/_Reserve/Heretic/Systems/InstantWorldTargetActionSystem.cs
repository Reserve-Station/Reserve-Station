using Content.Client.Actions;
using Content.Shared.Actions.Components;
using Content.Shared.Heretic;
using Content.Goobstation.Common.Heretic;
using Content.Shared._Reserve.Heretic.Events;
using Content.Shared._Reserve.Heretic.Systems;

namespace Content.Client._Reserve.Heretic.Systems;

public sealed partial class InstantWorldTargetActionSystem : SharedInstantWorldTargetActionSystem
{
    [Dependency] private ActionsSystem _actions = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ActionComponent, TryPerformInstantWorldTargetActionEvent>(OnTryPerform);
    }

    private void OnTryPerform(Entity<ActionComponent> ent, ref TryPerformInstantWorldTargetActionEvent args)
    {
        if (TryComp(ent, out WorldTargetActionComponent? comp) && comp.Event is InstantWorldTargetActionEvent)
            _actions.TriggerAction(ent, true);
    }
}
