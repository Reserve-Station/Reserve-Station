// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.Holoparasites;

[RegisterComponent]
public sealed partial class GuardianChargedStrikeComponent : Component
{
    [DataField] public EntProtoId Ability = "ActionReserveHoloparasiteCharger";
    [DataField] public SoundSpecifier ChargeSound = new SoundPathSpecifier("/Audio/Effects/sparks1.ogg");

    public EntityUid? AbilityEntity;
    public bool Charged;
}
