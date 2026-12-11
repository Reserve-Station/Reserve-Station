// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Chemistry.Reagent;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Reserve.Tools;

/// <summary>
/// WelderComponent-like refueling for solution-based weapons and tools.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState(true)]
public sealed partial class SolutionRefuelComponent : Component
{
    /// <summary>
    /// Name used for the popup ("The tank is already full").
    /// </summary>
    [DataField, AutoNetworkedField]
    public string Name = "tank";

    /// <summary>
    /// Name of the fuel solution.
    /// </summary>
    [DataField]
    public string FuelSolutionName = "Welder";

    /// <summary>
    /// Reagent that will be used as fuel.
    /// </summary>
    [DataField]
    public ProtoId<ReagentPrototype> FuelReagent = "WeldingFuel";

    /// <summary>
    /// Sound played when refilling.
    /// </summary>
    [DataField]
    public SoundSpecifier RefillSound = new SoundPathSpecifier("/Audio/Effects/refill.ogg");
}
