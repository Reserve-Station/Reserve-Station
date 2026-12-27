// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
namespace Content.Goobstation.Shared._Reserve.BloodCult;

/// <summary>
/// Only networks some cult member components to cultists.
/// </summary>
public sealed partial class CultNetworkingSystem : EntitySystem
{
    [Dependency] private BloodCultSystem _cult = default!;

    [SubscribeLocalEvent]
    private void OnCultistGetStateAttempt(Entity<BloodCultistComponent> ent, ref ComponentGetStateAttemptEvent args)
    {
        Handle(ent.Owner, ref args);
    }

    [SubscribeLocalEvent]
    private void OnMemberGetStateAttempt(Entity<BloodCultMemberComponent> ent, ref ComponentGetStateAttemptEvent args)
    {
        Handle(ent.Owner, ref args);
    }

    [SubscribeLocalEvent]
    private void OnLeaderGetStateAttempt(Entity<BloodCultLeaderComponent> ent, ref ComponentGetStateAttemptEvent args)
    {
        Handle(ent.Owner, ref args);
    }

    private void Handle(EntityUid member, ref ComponentGetStateAttemptEvent args)
    {
        // Replays have no player session.
        if (args.Player == null)
            return;

        args.Cancelled |= args.Player.AttachedEntity is not { } mob ||
                          !TryComp<BloodCultMemberComponent>(mob, out var viewer) ||
                          _cult.GetRole(mob)?.Comp.Rule is not { } rule ||
                          viewer.Rule != rule ||
                          !HasComp<Gamerule.BloodCultRuleComponent>(rule) ||
                          !TryComp<BloodCultMemberComponent>(member, out var membership) ||
                          membership.Rule != rule;
    }
}
