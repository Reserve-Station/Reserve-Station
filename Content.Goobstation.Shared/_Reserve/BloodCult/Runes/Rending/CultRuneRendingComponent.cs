// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.DoAfter;
using Robust.Shared.Audio;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Runes.Rending;

/// <summary>
/// Rune for sacraficing targets and summoning Nar'Sie.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class CultRuneRendingComponent : Component
{
    [DataField]
    public TimeSpan SummonTime = TimeSpan.FromSeconds(40);

    [DataField]
    public SoundSpecifier FinishedDrawingAudio =
        new SoundPathSpecifier("/Audio/_DV/CosmicCult/god_summon.ogg");

    /// <summary>
    /// Sound played to the entire server when starting to summon Nar'Sie.
    /// </summary>
    [DataField]
    public SoundSpecifier SummonAudio = new SoundPathSpecifier("/Audio/_DV/CosmicCult/colossus_ambience.ogg");

    [DataField]
    public EntProtoId NarsiePrototype = "MobNarsieSpawn";

    /// <summary>
    /// Used to track if the rune is being used right now.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool Active;

    /// <summary>
    /// Used to track the summon audio entity.
    /// </summary>
    [DataField]
    public EntityUid? AudioEntity;
}

[Serializable, NetSerializable]
public enum RendingRuneVisuals
{
    Active,
    Layer
}

[Serializable, NetSerializable]
public sealed partial class RendingRuneDoAfter : SimpleDoAfterEvent;

/// <summary>
/// Broadcast after summoning Nar'Sie.
/// </summary>
[ByRefEvent]
public record struct BloodCultNarsieSummonedEvent(EntityUid User);
