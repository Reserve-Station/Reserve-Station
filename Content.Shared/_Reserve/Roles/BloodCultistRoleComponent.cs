// Based on wwdpublic (White Dream) Blood Cult
using Robust.Shared.GameStates;

namespace Content.Shared.Roles.Components;

/// <summary>
/// Mind role marker for Blood Cultists.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class BloodCultistRoleComponent : BaseMindRoleComponent;
