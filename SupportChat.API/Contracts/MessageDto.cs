using SupportChat.Domain.Enums;

namespace SupportChat.API.Contracts;

public sealed record MessageDto(
    Guid Id,
    Guid ConversationId,
    string SenderId,
    ParticipantRole SenderRole,
    string Content,
    DateTime SentAt);
