// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Prototypes;

namespace Content.Shared._Reserve.ServerProtection.Chat;

[Prototype]
public sealed partial class ChatProtectionListPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Case-insensitive regexes, matched anywhere in the message.
    /// </summary>
    [DataField(required: true)]
    public List<string> Patterns { get; private set; } = new();
}
