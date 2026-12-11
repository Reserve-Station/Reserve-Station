// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Mind;
using Content.Server.Objectives.Systems;
using Content.Shared.Mind;
using Content.Shared.Objectives.Components;
using Content.Server.Heretic.EntitySystems;
using Content.Server._Goobstation.Objectives.Components;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Reserve.Heretic.Events;

using System.Numerics;
using Robust.Shared.Prototypes;
using Content.Shared.Heretic;
using Content.Shared.Heretic.Prototypes;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Goobstation.Common.Physics;
using Content.Server.Body.Systems;
using Content.Server.Antag;
using Content.Server.Roles;

namespace Content.Server._Goobstation.Objectives.Systems;

public sealed partial class HereticObjectiveSystem : EntitySystem
{
/* Reserve: removed
    [Dependency] private readonly NumberObjectiveSystem _number = default!;
*/
    // Reserve start: Trauma heretic
    [Dependency] private NumberObjectiveSystem _number = default!;
    [Dependency] private MindSystem _mind = default!;
    [Dependency] private HereticSystem _heretic = default!;
    // Reserve end

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<HereticKnowledgeConditionComponent, ObjectiveGetProgressEvent>(OnGetKnowledgeProgress);
        SubscribeLocalEvent<HereticSacrificeConditionComponent, ObjectiveGetProgressEvent>(OnGetSacrificeProgress);

        SubscribeLocalEvent<HereticComponent, IncrementHereticObjectiveProgressEvent>(OnIncrement); // Reserve: Trauma heretic
    }

/* Reserve: removed
    private void OnGetKnowledgeProgress(Entity<HereticKnowledgeConditionComponent> ent, ref ObjectiveGetProgressEvent args)
*/
    // Reserve start: Trauma heretic
    private void OnIncrement(Entity<HereticComponent> ent, ref IncrementHereticObjectiveProgressEvent args)
    {
        if (!TryComp(ent, out MindComponent? mind))
            return;

        if (!_mind.TryFindObjective((ent.Owner, mind), args.Proto, out var obj))
            return;

        CompOrNull<HereticSacrificeConditionComponent>(obj.Value)?.Sacrificed += args.Amount;

        _heretic.UpdateObjectiveProgress((ent, ent.Comp, mind));
    }

    private void OnGetKnowledgeProgress(Entity<HereticKnowledgeConditionComponent> ent,
        ref ObjectiveGetProgressEvent args)
    // Reserve end
    {
        var target = _number.GetTarget(ent);
/* Reserve: removed
        if (target != 0)
            args.Progress = MathF.Min(ent.Comp.Researched / target, 1f);
        else args.Progress = 1f;
*/
        args.Progress = target != 0 ? MathF.Min(ent.Comp.Researched / target, 1f) : 1f; // Reserve: Trauma heretic
    }
/* Reserve: removed
    private void OnGetSacrificeProgress(Entity<HereticSacrificeConditionComponent> ent, ref ObjectiveGetProgressEvent args)
*/

// Reserve start: Trauma heretic

    private void OnGetSacrificeProgress(Entity<HereticSacrificeConditionComponent> ent,
        ref ObjectiveGetProgressEvent args)

// Reserve end
    {
        var target = _number.GetTarget(ent);
/* Reserve: removed
        if (target != 0)
            args.Progress = MathF.Min(ent.Comp.Sacrificed / target, 1f);
        else args.Progress = 1f;
*/
        args.Progress = target != 0 ? MathF.Min(ent.Comp.Sacrificed / target, 1f) : 1f; // Reserve: Trauma heretic
    }
/* Reserve: removed
}
*/
} // Reserve: Trauma heretic
