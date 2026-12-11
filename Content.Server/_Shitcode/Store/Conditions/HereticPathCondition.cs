// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Store;
using Content.Server.Heretic.EntitySystems;
using Content.Shared._Shitcode.Heretic.Components;

using System.Numerics;
using Robust.Shared.Prototypes;
using Content.Shared.Heretic;
using Content.Shared.Heretic.Prototypes;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Goobstation.Common.Physics;
using Content.Server.Body.Systems;
using Content.Server.Antag;
using Content.Server.Roles;

namespace Content.Server.Store.Conditions;

public sealed partial class HereticPathCondition : ListingCondition
{
    [DataField]
/* Reserve: removed
    public HashSet<string>? Whitelist;
*/
    public HashSet<HereticPath>? Whitelist; // Reserve: Trauma heretic

    [DataField]
/* Reserve: removed
    public HashSet<string>? Blacklist;
*/
    public HashSet<HereticPath>? Blacklist; // Reserve: Trauma heretic

    [DataField]
    public int Stage;

    [DataField]
    public bool RequiresCanAscend;

// Reserve start: Trauma heretic

    [DataField]
    public int MinPassiveLevel;

// Reserve end

    public override bool Condition(ListingConditionArgs args)
    {
        var ent = args.EntityManager;
        var hereticSys = ent.System<HereticSystem>();

        if (!hereticSys.TryGetHereticComponent(args.Buyer, out var hereticComp, out _) &&
            !ent.TryGetComponent(args.Buyer, out hereticComp))
            return false;

        // Reserve start: Trauma heretic
        if (hereticComp.PassiveLevel < MinPassiveLevel)
            return false;
        // Reserve end

        if (RequiresCanAscend && !hereticComp.CanAscend)
            return false;

        if (Stage > hereticComp.PathStage)
            return false;

        if (Whitelist != null)
        {
            foreach (var white in Whitelist)
            { // Reserve: Trauma heretic
                if (hereticComp.CurrentPath == white)
                    return true;
            } // Reserve: Trauma heretic
            return false;
        }

/* Reserve: removed
        if (Blacklist != null)
*/
        // Reserve start: Trauma heretic
        if (Blacklist == null)
            return true;

        foreach (var black in Blacklist)
        // Reserve end
        {
/* Reserve: removed
            foreach (var black in Blacklist)
                if (hereticComp.CurrentPath == black)
                    return false;
            return true;
*/
            // Reserve start: Trauma heretic
            if (hereticComp.CurrentPath == black)
                return false;
            // Reserve end
        }

        return true;
    }
}
