// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;

namespace Content.Goobstation.Shared._Reserve.CorticalBorer.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class CorticalBorerAbilityRequiresChemicalsComponent : Component
{
    [DataField(required: true)]
    public int Chemicals;
}
