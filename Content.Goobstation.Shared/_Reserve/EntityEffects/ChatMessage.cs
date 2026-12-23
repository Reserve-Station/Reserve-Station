// SPDX-License-Identifier: AGPL-3.0-or-later
using Content.Shared.Chat;
using Content.Shared.EntityEffects;

namespace Content.Goobstation.Shared._Reserve.EntityEffects;

/// <summary>
/// Sends a message to the affected player.
/// </summary>
public sealed partial class ChatMessage : EntityEffectBase<ChatMessage>
{
    [DataField(required: true)] public ChatChannel Channel = ChatChannel.Server;
    [DataField(required: true)] public string Message = string.Empty;
    [DataField] public bool Localized;
    [DataField] public string? WrappedMessage;
    [DataField] public bool HideChat;
    [DataField] public Color? Color;
}
