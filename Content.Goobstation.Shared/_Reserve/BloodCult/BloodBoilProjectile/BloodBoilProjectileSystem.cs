// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Robust.Shared.Physics.Events;

namespace Content.Goobstation.Shared._Reserve.BloodCult.BloodBoilProjectile;

public sealed partial class BloodBoilProjectileSystem : EntitySystem
{
    [SubscribeLocalEvent]
    private void CheckCollision(Entity<BloodBoilProjectileComponent> ent, ref PreventCollideEvent args)
    {
        args.Cancelled |= args.OtherEntity != ent.Comp.Target;
    }
}
