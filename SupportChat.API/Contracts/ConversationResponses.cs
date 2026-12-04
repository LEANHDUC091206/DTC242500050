using SupportChat.Domain.Enums;

namespace SupportChat.API.Contracts;

public sealed record ParticipantResponse(
    Guid Id,
    string UserId,
    string UserName,
    ParticipantRole Role,
    DateTime JoinedAt);

public sealed record ConversationSummaryResponse(
    Guid Id,
    string Topic,
    ConversationStatus Status,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? ClosedAt);

public sealed record ConversationDetailsResponse(
    Guid Id,
    string Topic,
    ConversationStatus Status,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? ClosedAt,
    IReadOnlyList<ParticipantResponse> Participants);

public sealed record MessageResponse(
    Guid Id,
    Guid ConversationId,
    string SenderId,
    ParticipantRole SenderRole,
    string Content,
    DateTime SentAt);

public sealed record PagedMessagesResponse(
    IReadOnlyList<MessageResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);
