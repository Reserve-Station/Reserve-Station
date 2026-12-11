using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Tag;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Body.Prototypes;

namespace Content.Shared._Shitcode.Heretic.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class FleshPassiveComponent : Component
{
    public override bool SessionSpecific => true;

    // Reserve start: Trauma heretic
    [DataField]
    public List<ProtoId<DamageTypePrototype>> HealthChangeImmuneDamageTypes = new()
        { "Poison", "Radiation", "Asphyxiation", "Bloodloss", "Cellular", "Caustic" };
    // Reserve end

    [DataField]
    public EntityUid? Stomach; // Reserve: Trauma heretic

    [DataField]
    public float Heal = -1; // Reserve: Trauma heretic

    [DataField]
    public float BloodHeal = 3f; // Reserve: Trauma heretic

    [DataField]
    public float BleedHeal = -0.5f; // Reserve: Trauma heretic

    [DataField]
    public float OrganMultiplier = 2f;
    /* Reserve: removed

    [DataField]
    public float MeatMultiplier = 1.1f;
    */

    [DataField]
    public float BodyPartMultiplier = 5f;

    [DataField]
    public float MobMultiplier = 5f;

    [DataField]
    public float BrainMultiplier = 2f;

    [DataField]
    public float HumanMultiplier = 2f;

    [DataField]
    public float AscensionMultiplier = 2f;

    // Prevents heretics from vomiting when consuming flesh and other stuff // Reserve: Trauma heretic
    [DataField]
    public ProtoId<MetabolizerTypePrototype> FleshMetabolizer = "Vox"; // Reserve: Trauma heretic
}
