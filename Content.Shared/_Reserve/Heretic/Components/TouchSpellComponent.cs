using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Whitelist;
using Robust.Shared.Audio;

namespace Content.Shared._Reserve.Heretic.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class TouchSpellComponent : Component
{
    [DataField]
    public EntityWhitelist? TargetWhitelist;

    [DataField]
    public EntityWhitelist? TargetBlacklist;

    [DataField, AutoNetworkedField]
    public EntityUid? Action;

    [DataField]
    public TimeSpan Cooldown;

    [DataField]
    public LocId? Speech;

    [DataField]
    public SoundSpecifier? Sound;

    [DataField]
    public bool CanUseOnSelf;

    [DataField]
    public bool BypassNullrod;

    [DataField]
    public bool DeleteOnInvoke = true;
}
