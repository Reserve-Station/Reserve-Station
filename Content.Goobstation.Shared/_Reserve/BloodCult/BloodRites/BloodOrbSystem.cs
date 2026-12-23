// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Examine;
using Content.Goobstation.Shared._Reserve.BloodCult.Spells;

namespace Content.Goobstation.Shared._Reserve.BloodCult.BloodRites;

public sealed partial class BloodOrbSystem : EntitySystem
{
    [Dependency] private BloodCultSystem _cult = default!;

    [SubscribeLocalEvent]
    private void OnExamine(Entity<BloodOrbComponent> ent, ref ExaminedEvent args)
    {
        if (!_cult.IsCultist(args.Examiner))
            return;

        args.PushMarkup(Loc.GetString("cult-rites-stored", ("amount", ent.Comp.StoredBlood.ToString())));
        args.PushMarkup(Loc.GetString("cult-rites-orb-examine"));
    }

    [SubscribeLocalEvent]
    private void OnRitesUsed(Entity<BloodOrbComponent> ent, ref BloodRitesItemCreatedEvent args)
    {
        ent.Comp.StoredBlood = args.Cost + args.RemainingBlood;
        Dirty(ent);
    }
}
