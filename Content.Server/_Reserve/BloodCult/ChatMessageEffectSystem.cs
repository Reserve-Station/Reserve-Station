// SPDX-License-Identifier: AGPL-3.0-or-later
using Content.Server.Chat.Managers;
using Content.Shared.EntityEffects;
using Content.Goobstation.Shared._Reserve.EntityEffects;
using Robust.Shared.Player;

namespace Content.Server._Reserve.BloodCult;

public sealed partial class ChatMessageEffectSystem : EntityEffectSystem<ActorComponent, ChatMessage>
{
    [Dependency] private IChatManager _chat = default!;

    protected override void Effect(Entity<ActorComponent> entity, ref EntityEffectEvent<ChatMessage> args)
    {
        var effect = args.Effect;
        var message = effect.Localized ? Loc.GetString(effect.Message) : effect.Message;
        var wrapped = effect.WrappedMessage is { } text
            ? (effect.Localized ? Loc.GetString(text) : text) : message;
        _chat.ChatMessageToOne(effect.Channel, message, wrapped,
            args.User ?? entity.Owner, effect.HideChat, entity.Comp.PlayerSession.Channel, effect.Color);
    }
}
