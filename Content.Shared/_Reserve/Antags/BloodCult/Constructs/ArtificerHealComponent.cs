using Content.Shared.Damage;
using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.Antags.BloodCult.Constructs;

/// <summary>
/// Stores what damage types an artificer should heal on constructs when attacking them.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class ArtificerHealComponent : Component
{
    [DataField(required: true)]
    public DamageSpecifier Damage = default!;
}
