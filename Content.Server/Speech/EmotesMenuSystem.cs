// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Chat.Managers; // Reserve edit: rate limit menu emotes
using Content.Server.Chat.Systems;
using Content.Shared.Chat;
using Content.Shared.Players.RateLimiting; // Reserve edit: rate limit menu emotes
// using Content.Server.Chat.Systems; // Reserve edit: Fix warnings
using Robust.Shared.Prototypes;

namespace Content.Server.Speech;

public sealed partial class EmotesMenuSystem : EntitySystem
{
    [Dependency] private readonly IPrototypeManager _prototypeManager = default!;
    [Dependency] private readonly ChatSystem _chat = default!;
    [Dependency] private readonly IChatManager _chatManager = default!; // Reserve edit: rate limit menu emotes

    public override void Initialize()
    {
        base.Initialize();

        SubscribeAllEvent<PlayEmoteMessage>(OnPlayEmote);
    }

    private void OnPlayEmote(PlayEmoteMessage msg, EntitySessionEventArgs args)
    {
        var player = args.SenderSession.AttachedEntity;
        if (!player.HasValue)
            return;

        if (!_prototypeManager.Resolve(msg.ProtoId, out var proto) || proto.ChatTriggers.Count == 0)
            return;

        // Reserve edit: rate limit menu emotes like typed ones, the client cooldown is not enough against macros
        if (_chatManager.HandleRateLimit(args.SenderSession) != RateLimitStatus.Allowed)
            return;

        _chat.TryEmoteWithChat(player.Value, msg.ProtoId);
    }
}
