using Content.Shared.DoAfter;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Reserve.Antags.BloodCult.Runes.Components;

/// <summary>
/// Tracks an unfinished blood ring that can be carved into a Blood Cult rune or erased.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class CultRuneDrawingComponent : Component
{
    [DataField, AutoNetworkedField]
    public ProtoId<BloodCultRunePrototype>? Rune;

    [DataField, AutoNetworkedField]
    public TimeSpan TimeRemaining;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoNetworkedField, AutoPausedField]
    public TimeSpan StartedDrawing;

    [ViewVariables]
    public DoAfterId? ActiveDoAfter;

    [DataField]
    public SoundSpecifier EndDrawingSound = new SoundPathSpecifier("/Audio/_Reserve/Effects/BloodCult/blood.ogg")
    {
        Params = AudioParams.Default.WithMaxDistance(2f)
    };
}
