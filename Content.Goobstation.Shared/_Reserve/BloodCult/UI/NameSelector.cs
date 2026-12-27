// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
namespace Content.Goobstation.Shared._Reserve.BloodCult.UI;

[Serializable, NetSerializable]
public enum NameSelectorUiKey : byte
{
    Key
}

[Serializable, NetSerializable]
public sealed class NameSelectedMessage(string name) : BoundUserInterfaceMessage
{
    public readonly string Name = name;

    public static bool IsValidName(string value)
        => value.AsSpan().Trim().Length is > 0 and <= 64 && !value.Any(char.IsControl);
}
