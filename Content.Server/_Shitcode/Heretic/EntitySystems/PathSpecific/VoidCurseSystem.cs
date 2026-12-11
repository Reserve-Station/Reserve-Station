// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Temperature.Systems;
using Content.Shared.Atmos;
using Content.Shared.Speech.Muting;
using Content.Shared.StatusEffectNew;
using Content.Shared.Temperature.Components;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Void;
using Content.Shared._Reserve.Heretic.Systems.PathSpecific.Void;
using Robust.Shared.Timing;

using System.Numerics;
using Robust.Shared.Prototypes;
using Content.Shared.Heretic;
using Content.Shared.Heretic.Prototypes;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Goobstation.Common.Physics;
using Content.Server.Body.Systems;
using Content.Server.Antag;
using Content.Server.Roles;

using Content.Shared._Goobstation.Heretic.Systems;

namespace Content.Server._Goobstation.Heretic.EntitySystems.PathSpecific;

/* Reserve: removed
public sealed class VoidCurseSystem : SharedVoidCurseSystem
*/
public sealed partial class VoidCurseSystem : SharedVoidCurseSystem // Reserve: Trauma heretic
{
/* Reserve: removed
    [Dependency] private readonly TemperatureSystem _temp = default!;
    [Dependency] private readonly StatusEffectsSystem _statusEffect = default!;
*/
    // Reserve start: Trauma heretic
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private TemperatureSystem _temp = default!;
    [Dependency] private StatusEffectsSystem _status = default!;

    private static readonly EntProtoId StatusEffectMuted = "StatusEffectMuted";
    // Reserve end

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime; // Reserve: Trauma heretic
        var eqe = EntityQueryEnumerator<VoidCurseComponent>();
        while (eqe.MoveNext(out var uid, out var comp))
        {
/* Reserve: removed
            if (comp.Lifetime <= 0)
*/
            if (comp.Lifetime <= 0f) // Reserve: Trauma heretic
            {
/* Reserve: removed
                if (comp.Stacks <= 1)
*/
                if (comp.Stacks <= 1f) // Reserve: Trauma heretic
                    RemCompDeferred(uid, comp);
                else
                {
/* Reserve: removed
                    comp.Stacks -= 1;
*/
                    comp.Stacks -= 1f; // Reserve: Trauma heretic
                    RefreshLifetime(comp);
                    Dirty(uid, comp);
                }

                continue;
            }

/* Reserve: removed
            comp.Timer -= frameTime;
            if (comp.Timer > 0)
*/
            if (comp.NextUpdate > now) // Reserve: Trauma heretic
                continue;

/* Reserve: removed
            comp.Timer = 1f;
            comp.Lifetime -= 1f;
*/
            // Reserve start: Trauma heretic
            comp.NextUpdate = now + comp.Timer;

            comp.Lifetime -= (float) comp.Timer.TotalSeconds;
            // Reserve end

            Cycle((uid, comp));
        }
    }

    private void Cycle(Entity<VoidCurseComponent> ent)
    {
        if (TryComp<TemperatureComponent>(ent, out var temp))
        {
/* Reserve: removed
            // temperaturesystem is not idiotproof :(
            var t = temp.CurrentTemperature - 3f * ent.Comp.Stacks;
            _temp.ForceChangeTemperature(ent, Math.Clamp(t, Atmospherics.TCMB, Atmospherics.Tmax), temp);
*/
            // Reserve start: Trauma heretic
            // thermodymagics
            var heat = -2f * ent.Comp.Stacks * _temp.GetHeatCapacity(ent, temp);
            _temp.ChangeHeat(ent, heat, true, temp);
            // Reserve end
        }

/* Reserve: removed
        _statusEffect.TryAddStatusEffect<MutedComponent>(ent, "Muted", TimeSpan.FromSeconds(5), true);
*/
        // Reserve start: Trauma heretic
        if (ent.Comp.Stacks >= ent.Comp.MinStacksToMute)
            _status.TryUpdateStatusEffectDuration(ent.Owner, StatusEffectMuted, TimeSpan.FromSeconds(5));
        // Reserve end
    }
}
