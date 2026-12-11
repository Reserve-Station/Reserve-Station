using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
namespace Content.Shared._Reserve.Heretic.Components.PathSpecific.Ash;

[RegisterComponent]
public sealed partial class NightwatcherRebirthActionComponent : Component
{
    [DataField]
    public TimeSpan CooldownReductionPerVictim = TimeSpan.FromSeconds(10);

    [DataField]
    public TimeSpan MinCooldown = TimeSpan.FromSeconds(10);

    [DataField]
    public int LastTargets;
}
