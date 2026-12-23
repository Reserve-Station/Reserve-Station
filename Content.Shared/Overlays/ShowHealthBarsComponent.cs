// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage.Prototypes;
using Content.Shared.StatusIcon;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared.Overlays;

/// <summary>
/// This component allows you to see health bars above damageable mobs.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState(true)]
public sealed partial class ShowHealthBarsComponent : Component
{
    // Goobstation
    [DataField]
    public bool WorksInHands;

    /// <summary>
    /// Allows a guardian to see its linked host instead of every nearby mob.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool GuardianHostOnly;

    /// <summary>
    /// Displays health bars of the damage containers.
    /// </summary>
    [DataField, AutoNetworkedField] // Shitmed Change
    public List<ProtoId<DamageContainerPrototype>> DamageContainers = new()
    {
        "Biological"
    };

    [DataField]
    public ProtoId<HealthIconPrototype>? HealthStatusIcon = "HealthIconFine";
}
