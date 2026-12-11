using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Goobstation.Maths.FixedPoint;

namespace Content.Shared._Reserve.Heretic.Components.PathSpecific.Flesh;

[RegisterComponent, NetworkedComponent]
public sealed partial class SpawnMimicsOnDamageComponent : Component
{
    [DataField]
    public float DamageChanceRatio = 0.01f;

    [DataField]
    public FixedPoint2 MinDamage = 5;

    [DataField]
    public float GhoulHealthMultiplier = 0.5f;

    [DataField]
    public FixedPoint2 BaseGhoulHealth = 25;

    [DataField]
    public bool GiveBlade = true;

    [DataField]
    public bool MakeGhostRole = true;
}
