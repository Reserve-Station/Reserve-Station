// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Antag;
using Content.Server.Antag.Components;
using Content.Server._Reserve.BloodCult.Objectives;
using Content.Shared.NPC.Systems;
using Content.Shared._Starlight.CollectiveMind;
using Content.Shared.Mind;
using Content.Server._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.Roles;

namespace Content.Server._Reserve.BloodCult;

public sealed partial class ServerBloodCultSystem : BloodCultSystem
{
    [Dependency] private BloodCultRuleSystem _rule = default!;
    [Dependency] private SharedMindSystem _mind = default!;

    [Dependency] private NpcFactionSystem _faction = default!;
    private const string CultFaction = "BloodCult";

    public override bool Convert(EntityUid rule, EntityUid target)
        => _rule.Convert(rule, target);

    public override void ConvertConstruct(EntityUid rule, EntityUid target)
        => _rule.Convert(rule, target, true);

    public override void DeconvertConstruct(EntityUid target)
        => RemoveMembership(target);

    public override void Deconvert(EntityUid target)
    {
        RemoveMembership(target);
        if (!_mind.TryGetMind(target, out var mindId, out var mind))
            return;
        for (var i = mind.Objectives.Count - 1; i >= 0; i--)
        {
            var objective = mind.Objectives[i];
            if (HasComp<KillTargetCultComponent>(objective) || HasComp<NarSieObjectiveComponent>(objective))
                _mind.TryRemoveObjective(mindId, mind, i);
        }
        Role.MindRemoveRole<BloodCultistRoleComponent>((mindId, mind));
    }

    private void RemoveMembership(EntityUid target)
    {
        if (GetRule(target) is not { } rule)
            return;
        if (_mind.GetMind(target) is { } mind && TryComp<AntagSelectionComponent>(rule, out var antag))
            antag.AssignedMinds.RemoveAll(pair => pair.Item1 == mind);
        RemComp<BloodCultistComponent>(target);
        RemComp<BloodCultLeaderComponent>(target);
        RemComp<BloodCultMemberComponent>(target);
        rule.Comp.Constructs.Remove(target);
        _faction.RemoveFaction(target, CultFaction);
        if (TryComp<CollectiveMindComponent>(target, out var collective))
        {
            collective.Channels.Remove(CultFaction);
            Dirty(target, collective);
        }
    }
}
