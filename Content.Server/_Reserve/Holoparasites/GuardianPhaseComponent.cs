// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.Holoparasites;

[RegisterComponent]
public sealed partial class GuardianPhaseComponent : Component
{
    [DataField] public EntProtoId Ability = "ActionReserveHoloparasiteAssassin";
    [DataField] public TimeSpan Duration = TimeSpan.FromSeconds(8);
    [DataField] public TimeSpan Cooldown = TimeSpan.FromSeconds(15);
    [DataField] public float ExtendedRange = 25f;
    [DataField] public float PhaseSpeed = 1.5f;
    [DataField] public float StrikeMultiplier = 3f;

    public EntityUid? AbilityEntity;
    public TimeSpan? Deadline;
    public float NormalRange;
    public bool CreatedStealth;
    public float PreviousVisibility;
    public readonly Dictionary<string, (int Layer, int Mask)> CollisionSnapshot = new();
}
