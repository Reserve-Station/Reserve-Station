// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Instruments;
using Robust.Shared.Player;
using ActivatableUIComponent = Content.Shared.UserInterface.ActivatableUIComponent;

namespace Content.Server.Instruments;

[RegisterComponent, AutoGenerateComponentPause] // Reserve edit: Instrument toggle spam fix
public sealed partial class InstrumentComponent : SharedInstrumentComponent
{
    [Dependency] private readonly IEntityManager _entMan = default!;

    [ViewVariables] public float Timer = 0f;
    [ViewVariables] public int BatchesDropped = 0;
    [ViewVariables] public int LaggedBatches = 0;
    [ViewVariables] public int MidiEventCount = 0;
    [ViewVariables] public uint LastSequencerTick = 0;

    // Reserve edit start: Instrument toggle spam fix
    /// <summary>
    /// Starting to play makes every nearby client load a new synth, so starts are rate-limited.
    /// </summary>
    [ViewVariables, AutoPausedField] public TimeSpan NextStart = TimeSpan.Zero;

    /// <summary>
    /// Who received the last batch of notes, so held notes can be silenced for those who left.
    /// </summary>
    public Filter? Listeners;
    // Reserve edit end

    // TODO Instruments: Make this ECS
    public EntityUid? InstrumentPlayer =>
        _entMan.GetComponentOrNull<ActivatableUIComponent>(Owner)?.CurrentSingleUser
        ?? _entMan.GetComponentOrNull<ActorComponent>(Owner)?.PlayerSession.AttachedEntity;
}
