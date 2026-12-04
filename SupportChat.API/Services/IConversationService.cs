using SupportChat.Domain.Entities;
using SupportChat.Domain.Enums;

namespace SupportChat.API.Services;

public interface IConversationService
{
    Task<Conversation> CreateAsync(
        string topic,
        string customerId,
        string customerName,
        CancellationToken cancellationToken = default);

    Task<Conversation> JoinAsAgentAsync(
        Guid conversationId,
        string agentId,
        string agentName,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Conversation>> GetAllAsync(
        ConversationStatus? status,
        CancellationToken cancellationToken = default);

    Task<Conversation?> GetByIdAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Message> Items, int TotalCount)> GetMessagesAsync(
        Guid conversationId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Conversation?> CloseAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default);
}
