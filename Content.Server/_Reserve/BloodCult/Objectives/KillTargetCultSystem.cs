// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using System.Linq;
using Content.Server.Roles.Jobs;
using Content.Shared.Mind;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Objectives.Components;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;

namespace Content.Server._Reserve.BloodCult.Objectives;

public sealed partial class KillTargetCultSystem : EntitySystem
{
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private JobSystem _job = default!;
    [Dependency] private MetaDataSystem _metaData = default!;
    [Dependency] private SharedMindSystem _mind = default!;

    [SubscribeLocalEvent]
    private void OnAfterAssign(Entity<KillTargetCultComponent> ent, ref ObjectiveAfterAssignEvent args)
    {
        var rule = _cult.MindGetRule(args.MindId);
        ent.Comp.Rule = rule;
        if (rule is { } cultRule)
            UpdateTitle(ent, cultRule.Comp.OfferingTarget, cultRule.Comp.TargetSacrificed);
    }

    [SubscribeLocalEvent]
    private void OnCultTargetAssigned(ref CultTargetAssignedEvent args)
    {
        if (!TryComp<BloodCultRuleComponent>(args.Rule, out var rule))
            return;

        foreach (var obj in AllEntityQuery<KillTargetCultComponent>())
        {
            if (obj.Comp.Rule == args.Rule)
                UpdateTitle(obj, args.Target, rule.TargetSacrificed);
        }
    }

    private void UpdateTitle(Entity<KillTargetCultComponent> ent, EntityUid? target, bool sacrificed)
    {
        if (sacrificed)
        {
            // Retain the completed victim's name, if it was known.
            if (ent.Comp.Target != null)
                return;
            _metaData.SetEntityName(ent, Loc.GetString("objective-sacrifice-completed"));
            return;
        }

        ent.Comp.Target = target;
        var title = target is { } uid && _mind.GetMind(uid) is { } mind
            ? GetTitle(mind, ent.Comp.Title)
            : Loc.GetString("objective-sacrifice-pending");
        _metaData.SetEntityName(ent, title);
    }

    [SubscribeLocalEvent]
    private void OnGetProgress(Entity<KillTargetCultComponent> ent, ref ObjectiveGetProgressEvent args)
    {
        args.Progress = (_cult.MindGetRule(args.MindId)?.Comp.TargetSacrificed ?? false) ? 1f : 0f;
    }

    private string GetTitle(EntityUid target, LocId title)
    {
        var mind = Comp<MindComponent>(target);
        var targetName = mind.CharacterName ?? Name(mind.OwnedEntity ?? target);
        return _job.MindTryGetJobName(target, out var jobName)
            ? Loc.GetString(title, ("targetName", targetName), ("job", jobName))
            : Loc.GetString("objective-sacrifice-title-no-job", ("targetName", targetName));
    }

}
