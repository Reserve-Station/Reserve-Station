// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.DoAfter;
using Robust.Shared.Audio;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Runes;

/// <summary>
/// Item that allows blood cultists to draw runes.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class RuneDrawerComponent : Component
{
    [DataField]
    public TimeSpan EraseTime = TimeSpan.FromSeconds(4);

    [DataField]
    public SoundSpecifier StartDrawingSound = new SoundPathSpecifier("/Audio/_Reserve/BloodCult/butcher.ogg")
    {
        Params = AudioParams.Default.WithMaxDistance(4f)
    };
}

[Serializable, NetSerializable]
public enum RuneDrawerBuiKey : byte
{
    Key
}

[Serializable, NetSerializable]
public sealed class RuneDrawerSelectedMessage(ProtoId<BloodRunePrototype> rune) : BoundUserInterfaceMessage
{
    public readonly ProtoId<BloodRunePrototype> Rune = rune;
}

[Serializable, NetSerializable]
public sealed partial class RuneEraseDoAfterEvent : SimpleDoAfterEvent;

[Serializable, NetSerializable]
public sealed partial class DrawRuneDoAfterEvent : SimpleDoAfterEvent;
