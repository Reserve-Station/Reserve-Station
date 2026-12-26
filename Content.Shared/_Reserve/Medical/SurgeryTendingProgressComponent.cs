using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.Medical;

/// <summary>
/// Identifies the tissue treatment which opened or used this incision.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class SurgeryTendingProgressComponent : Component
{
    [DataField, AutoNetworkedField]
    public string DamageGroup = string.Empty;
}