// SPDX-License-Identifier: AGPL-3.0-or-later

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

namespace Content.Server.GameTicking.Rules.Components;

/* Reserve: removed
[RegisterComponent, Access(typeof(HereticRuleSystem))]
*/
[RegisterComponent] // Reserve: Trauma heretic
public sealed partial class HereticRuleComponent : Component
{
    [DataField]
/* Reserve: removed
    public MinMax RealityShiftPerHeretic = new(3, 4);
*/
    public int RealityShiftPerHeretic = 1; // Reserve: Trauma heretic

    [DataField]
/* Reserve: removed
    public EntProtoId RealityShift = "EldritchInfluence";

    public readonly List<EntityUid> Minds = new();
*/
    public bool HasAHereticAscended; // Reserve: Trauma heretic

    [DataField]
/* Reserve: removed
    public ProtoId<StoreTreePrototype> StoreTree = "HereticKnowledge";
*/
    public EntProtoId ERTEvent = "SpawnERTSecurity"; // Reserve: Trauma heretic

/* Reserve: removed
    public readonly List<ProtoId<StoreCategoryPrototype>> StoreCategories = new()
    {
        "HereticPathAsh",
        //"HereticPathLock",
        "HereticPathFlesh",
        "HereticPathBlade",
        "HereticPathVoid",
        "HereticPathRust",
        "HereticPathCosmos",
        "HereticPathSide",
    };
*/
    // Reserve start: Trauma heretic
    [DataField]
    public List<EntityUid> Minds = new();

    [DataField]
    public TimeSpan NextPassivePointUpdate;

    [DataField]
    public TimeSpan PassivePointCooldown = TimeSpan.FromMinutes(20);
    // Reserve end
}
