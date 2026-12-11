// Based on wwdpublic (White Dream) Blood Cult
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared._EinsteinEngines.Language;
using Content.Shared.StatusIcon;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Reserve.Antags.BloodCult.BloodCultist;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class BloodCultistComponent : Component
{
    public override bool SessionSpecific => true;

    [DataField]
    public ProtoId<FactionIconPrototype> StatusIcon { get; set; } = "BloodCultMember";

    [DataField]
    public ProtoId<LanguagePrototype> CultLanguageId { get; set; } = "Eldritch";

    [ViewVariables]
    public EntityUid? BloodSpear;

    [ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public FixedPoint2 StoredBloodAmount = FixedPoint2.Zero;

    public Color OriginalEyeColor = Color.White;
}
