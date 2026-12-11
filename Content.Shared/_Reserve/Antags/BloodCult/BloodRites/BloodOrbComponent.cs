using Content.Goobstation.Maths.FixedPoint;
using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.Antags.BloodCult.BloodRites;

/// <summary>
/// Stores blood that can be drained by Blood Rites.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class BloodOrbComponent : Component
{
    /// <summary>
    /// Total blood stored in the orb.
    /// </summary>
    [DataField, AutoNetworkedField]
    public FixedPoint2 StoredBlood = 50;
}
