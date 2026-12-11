// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared._Reserve.Antags.BloodCult.Items.BaseAura;
using Content.Shared.DoAfter;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Reserve.Antags.BloodCult.Items.ShadowShacklesAura;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ShadowShacklesAuraComponent : BaseAuraComponent
{
    [DataField]
    public EntProtoId ShacklesProto = "ShadowShackles";

    [DataField]
    public TimeSpan MuteDuration = TimeSpan.FromSeconds(5);

    [DataField]
    public float DistanceThreshold = 1.5f;

    [ViewVariables(VVAccess.ReadOnly), AutoNetworkedField]
    public EntityUid Shackles;

    [ViewVariables(VVAccess.ReadOnly), AutoNetworkedField]
    public EntityUid Target;
}

[Serializable, NetSerializable]
public sealed partial class ShadowShacklesDoAfterEvent : SimpleDoAfterEvent;
