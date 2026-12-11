using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Whitelist;
using Robust.Shared.Audio;

namespace Content.Shared._Reserve.Heretic.Components;

/// <summary>
/// Converte items that pass the whitelist into papers after a doafter
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class EldritchPaperConverterComponent : Component
{
    [DataField]
    public EntProtoId<EldritchPaperComponent> PaperProto = "EldritchPaper";

    [DataField]
    public TimeSpan DoAfterTime = TimeSpan.FromSeconds(1);

    [DataField, AutoNetworkedField]
    public EntityWhitelist? Whitelist;

    [DataField, AutoNetworkedField]
    public EntityWhitelist? Blacklist;

    [DataField]
    public SoundSpecifier ConvertSound = new SoundPathSpecifier("/Audio/_Goobstation/Items/handling/paper_use.ogg");

    [DataField]
    public SpriteSpecifier VerbIcon = new SpriteSpecifier.Rsi(new("/Textures/Objects/Misc/bureaucracy.rsi"), "paper");
}
