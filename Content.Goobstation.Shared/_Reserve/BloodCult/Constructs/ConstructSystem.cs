// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Constructs;

/// <summary>
/// Tracks constructs in the blood cult gamerule.
/// </summary>
public sealed partial class ConstructSystem : EntitySystem
{
    [Dependency] private BloodCultSystem _cult = default!;

    [SubscribeLocalEvent]
    private void OnCultAssigned(Entity<ConstructComponent> ent, ref CultAssignedEvent args)
    {
        var rule = args.Rule;
        if (!rule.Comp.Constructs.Contains(ent.Owner))
            rule.Comp.Constructs.Add(ent.Owner);
    }

    [SubscribeLocalEvent]
    private void OnShutdown(Entity<ConstructComponent> ent, ref ComponentShutdown args)
    {
        if (_cult.GetRule(ent) is not { } rule)
            return;

        rule.Comp.Constructs.Remove(ent);
    }
}
