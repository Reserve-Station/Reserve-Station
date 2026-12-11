using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Actions;
using Content.Shared.Toggleable;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Ash;

namespace Content.Shared._Reserve.Heretic.Systems.PathSpecific.Ash;

public sealed partial class ToggleActionSystem : EntitySystem
{
    [Dependency] private SharedActionsSystem _actions = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ToggleActionComponent, ToggleActionEvent>(OnToggle);
    }

    private void OnToggle(Entity<ToggleActionComponent> ent, ref ToggleActionEvent args)
    {
        _actions.SetToggled(args.Action.AsNullable(), !args.Action.Comp.Toggled);
    }
}
