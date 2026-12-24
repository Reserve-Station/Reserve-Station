// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Shared._Reserve.CorticalBorer;
using Content.Goobstation.Shared._Reserve.CorticalBorer.Components;
using Content.Shared.Alert.Components;

namespace Content.Goobstation.Client._Reserve.CorticalBorer;

/// <inheritdoc/>
public sealed partial class CorticalBorerSystem : SharedCorticalBorerSystem
{
    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CorticalBorerComponent, GetGenericAlertCounterAmountEvent>(OnGetCounterAmount);
    }

    private void OnGetCounterAmount(Entity<CorticalBorerComponent> ent, ref GetGenericAlertCounterAmountEvent args)
    {
        if (args.Handled)
            return;

        if (ent.Comp.ChemicalAlert != args.Alert)
            return;

        args.Amount = ent.Comp.ChemicalPoints;
    }
}
