// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared._White.RadialSelector;
using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.Antags.BloodCult.TimedFactory;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true)]
public sealed partial class TimedFactoryComponent : Component
{
    [DataField, AutoNetworkedField]
    public bool Active = true;

    [DataField(required: true)]
    public List<RadialSelectorEntry> Entries = new();

    [DataField]
    public float Cooldown = 240;

    [ViewVariables(VVAccess.ReadOnly), AutoNetworkedField]
    public TimeSpan EndTime = TimeSpan.Zero;
}
