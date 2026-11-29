using SupportChat.Domain.Enums;

namespace SupportChat.Domain.Events;

public sealed record ChatMessageReceivedEvent(
    Guid MessageId,
    Guid ConversationId,
    string SenderId,
    ParticipantRole SenderRole,
    string Content,
    DateTime SentAt);
