// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Destructible;
using Content.Shared.Destructible;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Rust;
using Content.Shared._Shitcode.Heretic.Systems;
using Content.Shared._Reserve.Heretic.Systems.PathSpecific.Rust;

namespace Content.Server._Shitcode.Heretic.EntitySystems.PathSpecific;

/* Reserve: removed
public sealed class RustChargeSystem : SharedRustChargeSystem
*/
public sealed partial class RustChargeSystem : SharedRustChargeSystem // Reserve: Trauma heretic
{
/* Reserve: removed
    [Dependency] private readonly DestructibleSystem _destructible = default!;
*/
    [Dependency] private DestructibleSystem _destructible = default!; // Reserve: Trauma heretic

    protected override void DestroyStructure(EntityUid uid, EntityUid user)
    {
        base.DestroyStructure(uid, user);

// Reserve start: Trauma heretic

        if (TryComp(uid, out RustRequiresPathStageComponent? rusty) && rusty.PathStage > 10)
            return;

// Reserve end

        if (!TryComp(uid, out DestructibleComponent? destructible) || destructible.Thresholds.Count == 0)
        {
            Del(uid);
            return;
        }

        var threshold = destructible.Thresholds[^1];
        RaiseLocalEvent(uid, new DamageThresholdReached(destructible, threshold), true);
        _destructible.Execute(threshold, uid, user);
    }
}
