using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Curses.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class CurseOfParalysisStatusEffectComponent : Component
{
    [DataField]
    public bool WasParalyzed;
}
