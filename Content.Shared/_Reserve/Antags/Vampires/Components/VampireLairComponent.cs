using Robust.Shared.GameStates;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Reserve.Antags.Vampires.Components;

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class VampireLairComponent : Component
{
    [DataField, AutoNetworkedField]
    public EntityUid? Vampire;

    [DataField]
    public EntityUid? Rune;

    [DataField]
    public TimeSpan PopupCooldown = TimeSpan.FromSeconds(3f);

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoNetworkedField]
    [AutoPausedField]
    public TimeSpan NextPopup;
}
