using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Body;
using Content.Shared.EntityEffects;
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Whitelist;

namespace Content.Shared._Reserve.Heretic.Components.Ghoul;

[RegisterComponent, NetworkedComponent]
public sealed partial class LordOfTheNightComponent : Component
{

    /// <summary>
    /// Set to true when flesh heretic mind gets added.
    /// Used to apply FleshHereticMindComponent SustainedDamage to the worm
    /// </summary>
    [DataField]
    public bool HereticInitialized;

    [DataField]
    public EntityWhitelist ArmWhitelist = new()
    {
        Tags = new() { "PartArm" },
    };

    [DataField]
    public EntityWhitelist UnanchorWhitelist = new()
    {
        Components = new[] { "Door", "Destructible" },
        Tags = new() { "Window", "Structure", "Wall" },
    };

    [DataField]
    public EntityWhitelist PushBlacklist = new()
    {
        Tags = new() { "FleshWormSegment" },
    };

    [DataField]
    public FixedPoint2 HealPerArm = 250;

    [DataField]
    public FixedPoint2 HealthPerSegment = 250;

    [DataField]
    public float ArmDelimbChance = 0.25f;

    [DataField(required: true)]
    public EntityEffect[] MadnessEffects;

    [DataField]
    public float MadnessRange = 8f;

    [DataField]
    public EntProtoId TransformAction = "ActionHereticFleshTransform";

    [DataField]
    public float ForceMultiplier = 0.1f;
}
