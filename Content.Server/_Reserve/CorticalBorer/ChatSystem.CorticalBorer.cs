// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Speech.EntitySystems;
using Content.Shared.Chat;
using Content.Shared.Database;
using Content.Shared.Ghost;
using Content.Shared._EinsteinEngines.Language;
using Content.Shared.IdentityManagement;
using Content.Goobstation.Common.Chat;
using Robust.Shared.Utility;

namespace Content.Server.Chat.Systems;

public sealed class CheckTargetedSpeechEvent : EntityEventArgs
{
    public List<InGameICChatType> ChatTypeIgnore = new();
    public List<EntityUid> Targets = new();
}

public sealed partial class ChatSystem
{
    private bool TrySendCorticalBorerDirect(EntityUid source, string message, ChatTransmitRange range,
        string? nameOverride, LanguagePrototype language, InGameICChatType desiredType, bool hideLog)
    {
        var ev = new CheckTargetedSpeechEvent();
        RaiseLocalEvent(source, ev);
        if (ev.Targets.Count == 0 || ev.ChatTypeIgnore.Contains(desiredType))
            return false;

        SendEntityDirect(source, message, range, nameOverride, language, ev.Targets, hideLog);
        return true;
    }


    private void SendEntityDirect(
        EntityUid source,
        string originalMessage,
        ChatTransmitRange range,
        string? nameOverride,
        LanguagePrototype language,
        List<EntityUid> recipients,
        bool hideLog = false)
    {
        var message = TransformSpeech(source, FormattedMessage.RemoveMarkupOrThrow(originalMessage), language);
        if (message.Length == 0)
            return;

        string name;
        if (nameOverride != null)
        {
            name = nameOverride;
        }
        else
        {
            var nameEv = new TransformSpeakerNameEvent(source, Name(source));
            RaiseLocalEvent(source, nameEv);
            name = nameEv.VoiceName;
        }
        name = FormattedMessage.EscapeText(name);

        var wrappedMessage = Loc.GetString("chat-manager-entity-say-direct-wrap-message",
            ("entityName", name), ("message", FormattedMessage.EscapeText(message)));

        foreach (var (session, data) in GetRecipients(source, WhisperMuffledRange))
        {
            if (session.AttachedEntity is not { Valid: true })
                continue;
            var listener = session.AttachedEntity.Value;

            if (MessageRangeCheck(session, data, range) != MessageRangeCheckResult.Full ||
                !recipients.Contains(listener) &&
                !HasComp<GhostComponent>(listener))
                continue;

            _chatManager.ChatMessageToOne(ChatChannel.CollectiveMind, message, wrappedMessage, source, false, session.Channel);
        }

        if (hideLog)
            return;

        if (originalMessage == message)
        {
            if (name != Name(source))
                _adminLogger.Add(LogType.Chat, LogImpact.Low, $"Direct messaged from {ToPrettyString(source):user} as {name}: {originalMessage}.");
            else
                _adminLogger.Add(LogType.Chat, LogImpact.Low, $"Direct messaged from {ToPrettyString(source):user}: {originalMessage}.");
        }
        else
        {
            if (name != Name(source))
            {
                _adminLogger.Add(LogType.Chat, LogImpact.Low,
                    $"Direct messaged from {ToPrettyString(source):user} as {name}, original: {originalMessage}, transformed: {message}.");
            }
            else
            {
                _adminLogger.Add(LogType.Chat, LogImpact.Low,
                    $"Direct messaged from {ToPrettyString(source):user}, original: {originalMessage}, transformed: {message}.");
            }
        }
    }
}
