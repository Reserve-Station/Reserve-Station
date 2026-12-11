// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Traitor.Uplink;
using Content.Shared._Reserve.JobListings;
using Content.Shared._Reserve.Traitor;
using Content.Shared.Implants;
using Content.Shared.Mind;

namespace Content.Server._Reserve.JobListings;

/// <inheritdoc />
public sealed partial class ServerJobListingsImplantSystem : JobListingsImplantSystem
{
    [Dependency] private readonly SharedMindSystem _mind = default!;

    [SubscribeLocalEvent(after: [typeof(UplinkSystem)])]
    private void OnImplantImplanted(Entity<JobListingsImplantComponent> ent, ref ImplantImplantedEvent args)
    {
        if (_mind.TryGetMind(args.Implanted, out var mindId, out _))
        {
            var ev = new UplinkRelinkedEvent(ent.Owner, ent.Owner, mindId);
            RaiseLocalEvent(ref ev);
        }

        if (HasComp<RemoteJobListingsComponent>(ent))
            AddAction(ent);
    }
}
