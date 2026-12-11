// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Maths.FixedPoint;
using Content.Server.GameTicking.Rules;
using Content.Server._Reserve.Heretic.Components;
using Content.Server._Reserve.Heretic.Components.PathSpecific;
using Content.Server._Reserve.Heretic.Systems;
using Content.Server._Reserve.Heretic.Systems.PathSpecific;
using Content.Server.Heretic.Components;
using Content.Server.Heretic.Components.PathSpecific;
using Content.Server.Heretic.EntitySystems.PathSpecific;
using Content.Shared.Heretic;
using Content.Shared.IdentityManagement;
using Content.Shared._Reserve.Heretic.Components.Side;
using Content.Shared._Reserve.Heretic.Systems.Side;

using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.Systems;

namespace Content.Server.Heretic.EntitySystems;

/* Reserve: removed
public sealed class ShadowCloakSystem : SharedShadowCloakSystem
*/
public sealed partial class ShadowCloakSystem : SharedShadowCloakSystem // Reserve: Trauma heretic
{
/* Reserve: removed
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IdentitySystem _identity = default!;
*/
    [Dependency] private IdentitySystem _identity = default!; // Reserve: Trauma heretic

    private static readonly TimeSpan SustainedDamageReductionInterval = TimeSpan.FromSeconds(1);
    private TimeSpan _nextUpdate = TimeSpan.Zero;

    protected override void Startup(Entity<ShadowCloakedComponent> ent)
    {
        base.Startup(ent);

        _identity.QueueIdentityUpdate(ent);
    }

    protected override void Shutdown(Entity<ShadowCloakedComponent> ent)
    {
        base.Shutdown(ent);

        _identity.QueueIdentityUpdate(ent);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

/* Reserve: removed
        var now = _timing.CurTime;
*/
        var now = Timing.CurTime; // Reserve: Trauma heretic

        if (_nextUpdate > now)
            return;

        _nextUpdate = now + SustainedDamageReductionInterval;

        var shadowCloakedQuery = EntityQueryEnumerator<ShadowCloakEntityComponent>();
        while (shadowCloakedQuery.MoveNext(out _, out var comp))
        {
            comp.SustainedDamage =
                FixedPoint2.Max(comp.SustainedDamage - comp.SustainedDamageReductionRate, FixedPoint2.Zero);
        }
    }
}
