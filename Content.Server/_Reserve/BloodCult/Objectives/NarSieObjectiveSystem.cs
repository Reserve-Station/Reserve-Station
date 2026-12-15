// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Objectives.Components;
using Content.Goobstation.Shared._Reserve.BloodCult;

namespace Content.Server._Reserve.BloodCult.Objectives;

public sealed partial class NarSieObjectiveSystem : EntitySystem
{
    [Dependency] private BloodCultSystem _cult = default!;

    [SubscribeLocalEvent]
    private void OnGetProgress(Entity<NarSieObjectiveComponent> ent, ref ObjectiveGetProgressEvent args)
    {
        args.Progress = (_cult.MindGetRule(args.MindId)?.Comp.NarSieSummoned ?? false) ? 1f : 0f;
    }
}
