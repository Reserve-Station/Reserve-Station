using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Components;

/// <summary>
/// Heretic paper that stores an item inside, created using <see cref="EldritchPaperConverterComponent"/>
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class EldritchPaperComponent : Component
{
    /// <summary>
    /// Container slot where items are put
    /// </summary>
    [DataField]
    public string Slot = "item";

    /// <summary>
    /// Visual scale for item overlay on the paper
    /// </summary>
    [DataField]
    public Vector2 ItemScale = new Vector2(0.375f);

    /// <summary>
    /// Used to add/clear layers of item stored when appearance changes
    /// </summary>
    [ViewVariables]
    public int AddedLayers;
}

[Serializable, NetSerializable]
public enum EldritchPaperVisuals : byte
{
    Item,
}
