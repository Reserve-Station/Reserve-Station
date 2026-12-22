// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Actions;
using Content.Shared.Actions.Events;
using Content.Shared.EntityConditions;
using Content.Shared.EntityEffects;
using Robust.Shared.Timing;

namespace Content.Goobstation.Shared._Reserve.Actions;

public sealed partial class EffectActionSystem : EntitySystem
{
    [Dependency] private SharedEntityEffectsSystem _effects = default!;
    [Dependency] private SharedEntityConditionsSystem _conditions = default!;

    [SubscribeLocalEvent]
    private void OnActionPerformed(Entity<EffectActionComponent> ent, ref ActionPerformedEvent args)
    {
        var user = args.Performer;
        if (ent.Comp.OnPerformed)
            _effects.ApplyEffects(user, ent.Comp.Effects, user: user);
    }

    [SubscribeLocalEvent]
    private void OnInstantAction(Entity<EffectActionComponent> ent, ref EffectInstantActionEvent args)
    {
        var user = args.Performer;
        _effects.ApplyEffects(user, ent.Comp.Effects, user: user);
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnTargetAction(Entity<EffectActionComponent> ent, ref EffectTargetActionEvent args)
    {
        var user = args.Performer;
        _effects.ApplyEffects(args.Target, ent.Comp.Effects, user: user);
        args.Handled = true;
    }

}
