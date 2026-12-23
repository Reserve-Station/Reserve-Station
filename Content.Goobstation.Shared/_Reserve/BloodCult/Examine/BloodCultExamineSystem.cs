// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes;
using Content.Shared.Examine;
using Content.Shared.Ghost;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Examine;

public sealed partial class BloodCultExamineSystem : EntitySystem
{
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private EntityQuery<GhostComponent> _ghostQuery = default!;

    [SubscribeLocalEvent]
    private void OnCosmicCultExamined(Entity<BloodCultExamineComponent> ent, ref ExaminedEvent args)
    {
        var invokers = TryComp<CultRuneComponent>(ent, out var rune) ? rune.RequiredInvokers : 1;
        PushExamine(Loc.GetString(ent.Comp.Text, ("invokers", invokers)), ref args);
    }

    public void PushExamine(string text, ref ExaminedEvent args)
    {
        if (_cult.IsCultist(args.Examiner) || _ghostQuery.HasComp(args.Examiner))
            args.PushMarkup($"[color=#dc143c]{text}[/color]");
    }
}
