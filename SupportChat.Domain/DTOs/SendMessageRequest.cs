using SupportChat.Domain.Enums;

namespace SupportChat.Domain.DTOs;

public sealed record SendMessageRequest(
    Guid ConversationId,
    string SenderId,
    ParticipantRole SenderRole,
    string Content);
