using Content.Shared.Damage;
using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.Heretic.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class ShadowGrappleProjectileComponent : Component
{
    [DataField]
    public DamageSpecifier DamageOnHit = new();

    [DataField]
    public TimeSpan StunTime = TimeSpan.FromSeconds(2);

    [DataField]
    public float BreakLightsRange = 2f;

    [DataField]
    public bool BreakLights = true;

    [DataField]
    public bool PullUser = true;

    [DataField]
    public float MinJointLength = 0.35f;
}
