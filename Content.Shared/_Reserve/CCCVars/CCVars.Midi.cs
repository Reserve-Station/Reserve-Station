// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

public sealed partial class CCVars
{
    /// <summary>
    /// Minimum seconds between an instrument starting to play. Each start makes every nearby client
    /// load a new synth, so spamming MIDI input or band joins would lag everyone around.
    /// </summary>
    public static readonly CVarDef<float> MidiStartCooldown =
        CVarDef.Create("midi.start_cooldown", 2f, CVar.SERVERONLY);
}
