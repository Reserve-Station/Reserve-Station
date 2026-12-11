// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage;
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Chemistry.Reagent;
using Robust.Shared.Prototypes;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._Goobstation.Heretic.Components;

[RegisterComponent]
public sealed partial class LeechingWalkComponent : Component
{
    public override bool SessionSpecific => true;

    [DataField]
    public FixedPoint2 BoneHeal = -5;

    [DataField]
    /* Reserve: removed
    public DamageSpecifier ToHeal = new()
    {
        DamageDict =
        {
            {"Blunt", -1},
            {"Slash", -1},
            {"Piercing", -1},
            {"Heat", -1},
            {"Cold", -1},
            {"Shock", -1},
            {"Asphyxiation", -1},
            {"Bloodloss", -1},
            {"Caustic", -1},
            {"Poison", -1},
            {"Radiation", -1},
            {"Cellular", -1},
            {"Holy", -1},
        },
    };

    [DataField]
    */
    public float StaminaHeal = 5f;

    [DataField]
    public float ChemPurgeRate = 3f;

    [DataField]
    // Reserve start: Trauma heretic
    public ProtoId<ReagentPrototype>[] ExcludedReagents =
        ["EldritchEssence", "CrucibleSoul", "DuskAndDawn", "WoundedSoldier", "NewbornEther"];
    // Reserve end

    [DataField]
    public FixedPoint2 BloodHeal = 5f;

    [DataField]
    public TimeSpan StunReduction = TimeSpan.FromSeconds(0.5f);

    [DataField]
    public float TargetTemperature = 310f;
    // Reserve start: Trauma heretic

    [DataField]
    public List<EntProtoId> RemovedStatusEffects = new()
    {
        "StatusEffectForcedSleeping",
        "StatusEffectDrowsiness",
        "StatusEffectSeeingRainbow",
        "StatusEffectBlurryVision",
        "StatusEffectBlindness"
    };
    // Reserve end
}
