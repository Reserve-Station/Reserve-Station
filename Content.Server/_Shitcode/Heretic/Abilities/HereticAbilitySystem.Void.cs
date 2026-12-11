// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Common.Religion;
using Content.Server.GameTicking.Rules;
using Content.Server._Reserve.Heretic.Components;
using Content.Server._Reserve.Heretic.Components.PathSpecific;
using Content.Server._Reserve.Heretic.Systems;
using Content.Server._Reserve.Heretic.Systems.PathSpecific;
using Content.Server.Heretic.Components;
using Content.Server.Heretic.Components.PathSpecific;
using Content.Server.Heretic.EntitySystems;
using Content.Server.Heretic.EntitySystems.PathSpecific;
using Content.Shared.Heretic;
using Content.Server.Polymorph.Components;
using Content.Shared.Polymorph;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Void;
using Content.Shared._Reserve.Heretic.Events;

using Robust.Shared.Prototypes;
using Content.Shared._Shitcode.Heretic.Components;

namespace Content.Server.Heretic.Abilities;

public sealed partial class HereticAbilitySystem
{
/* Reserve: removed
    private static readonly EntProtoId<VoidAscensionAuraComponent> VoidAuraId = "VoidAscensionAura";

    protected override void SubscribeVoid()
    {
        base.SubscribeVoid();

        SubscribeLocalEvent<HereticAscensionVoidEvent>(OnAscensionVoid);

        SubscribeLocalEvent<HereticVoidPrisonEvent>(OnVoidPrison);

        SubscribeLocalEvent<VoidPrisonComponent, PolymorphedEvent>(OnPrisonRevert);
    }

*/
    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnPrisonRevert(Entity<VoidPrisonComponent> ent, ref PolymorphedEvent args)
    {
        if (!args.IsRevert)
            return;

        Spawn(ent.Comp.EndEffect, Transform(ent).Coordinates);
        Voidcurse.DoCurse(args.NewEntity);
    }

/* Reserve: removed
    private void OnAscensionVoid(HereticAscensionVoidEvent args)
    {
        if (!args.Negative)
            SpawnAttachedTo(VoidAuraId, args.Heretic.ToCoordinates());
        else
        {
            var childEnumerator = Transform(args.Heretic).ChildEnumerator;
            while (childEnumerator.MoveNext(out var child))
            {
                if (HasComp<VoidAscensionAuraComponent>(child))
                    QueueDel(child);
            }
        }
    }

*/
    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnVoidPrison(HereticVoidPrisonEvent args)
    {
        var target = args.Target;

        if (!HasComp<PolymorphableComponent>(target) || HasComp<VoidPrisonComponent>(target))
            return;

        if (!TryUseAbility(args))
            return;

        args.Handled = true;

        var ev = new BeforeCastTouchSpellEvent(target);
/* Reserve: removed
        RaiseLocalEvent(target, ev, true);
*/
        RaiseLocalEvent(target, ev, true); // Reserve: Trauma heretic
        if (ev.Cancelled)
            return;

        _poly.PolymorphEntity(target, args.Polymorph);
    }
}
