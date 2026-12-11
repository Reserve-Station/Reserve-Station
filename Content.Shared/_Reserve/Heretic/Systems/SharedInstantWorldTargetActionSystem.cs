using Content.Shared.Actions;
using Content.Shared.Actions.Components;
using Content.Shared.Administration.Logs;
using Content.Shared.Database;
using Content.Shared.Heretic;
using Content.Goobstation.Common.Heretic;
using Content.Shared._Reserve.Heretic.Events;
using Robust.Shared.Map;

namespace Content.Shared._Reserve.Heretic.Systems;

public abstract partial class SharedInstantWorldTargetActionSystem : EntitySystem
{
    [Dependency] private ISharedAdminLogManager _adminLogger = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<WorldTargetActionComponent, ValidateInstantWorldTargetActionEvent>(OnValidate);
    }

    private void OnValidate(Entity<WorldTargetActionComponent> ent, ref ValidateInstantWorldTargetActionEvent args)
    {
        if (ent.Comp.Event is not InstantWorldTargetActionEvent instantWorldEv)
        {
            args.Result = false;
            return;
        }

        instantWorldEv.Target = EntityCoordinates.Invalid;
        instantWorldEv.Entity = null;

        _adminLogger.Add(LogType.Action,
            $"{ToPrettyString(args.User):user} is performing the {Name(ent):action} action provided by {ToPrettyString(args.Provider):provider}.");

        args.Result = true;
    }
}
