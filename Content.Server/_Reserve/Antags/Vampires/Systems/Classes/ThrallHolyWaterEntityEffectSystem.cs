// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Reserve.Antags.Vampires.Components;
using Content.Shared._Reserve.Antags.Vampires.EntityEffects;
using Content.Shared.EntityEffects;
using Content.Shared.Popups;

namespace Content.Server._Reserve.Antags.Vampires.Systems.Classes;

public sealed partial class ThrallHolyWaterEntityEffectSystem : EntityEffectSystem<VampireThrallComponent, ThrallHolyWater>
{
    [Dependency] private readonly SharedPopupSystem _popup = default!;

    protected override void Effect(Entity<VampireThrallComponent> entity, ref EntityEffectEvent<ThrallHolyWater> args)
    {
        entity.Comp.HolyWaterConsumed += args.Effect.Units * args.Scale;
        if (entity.Comp.HolyWaterConsumed < entity.Comp.HolyWaterToBreakFree)
            return;

        _popup.PopupEntity(Loc.GetString("vampire-thrall-holy-water-freed"), entity, entity, PopupType.Medium);
        RemCompDeferred<VampireThrallComponent>(entity);
    }
}
