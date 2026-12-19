// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Dataset;
using Robust.Shared.Audio;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Items;

[RegisterComponent, NetworkedComponent]
public sealed partial class ShuttleCurseComponent : Component
{
    [DataField]
    public TimeSpan DelayTime = TimeSpan.FromMinutes(3);

    [DataField]
    public SoundSpecifier ScatterSound = new SoundCollectionSpecifier("GlassBreak");

    [DataField]
    public ProtoId<LocalizedDatasetPrototype> CurseMessages = "BloodCultShuttleCurses";
}
