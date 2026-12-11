using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Tag;

namespace Content.Shared._Shitcode.Heretic.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CosmicFieldComponent : Component
{
    [DataField, AutoNetworkedField]
    public int Strength;

    [DataField]
    public SoundSpecifier BombDefuseSound = new SoundPathSpecifier("/Audio/Effects/lightburn.ogg");

    [DataField]
    public LocId BombDefusePopup = "cosmic-field-component-bomb-defused-message";
    // Reserve start: Trauma heretic

    [DataField]
    public ProtoId<TagPrototype> IgnoredTag = "GrenadeIgnoreCosmicField";
    // Reserve end
}
