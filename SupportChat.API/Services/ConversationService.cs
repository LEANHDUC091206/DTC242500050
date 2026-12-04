using Microsoft.EntityFrameworkCore;
using SupportChat.Domain.Entities;
using SupportChat.Domain.Enums;
using SupportChat.Domain.Persistence;

namespace SupportChat.API.Services;

public sealed class ConversationService : IConversationService
{
    private const int MaximumPageSize = 100;
    private readonly AppDbContext _dbContext;

    public ConversationService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Conversation> CreateAsync(
        string topic,
        string customerId,
        string customerName,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            Topic = topic.Trim(),
            Status = ConversationStatus.Waiting,
            CreatedAt = now,
            UpdatedAt = now
        };

        conversation.Participants.Add(new Participant
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            UserId = customerId.Trim(),
            UserName = customerName.Trim(),
            Role = ParticipantRole.Customer,
            JoinedAt = now
        });

        _dbContext.Conversations.Add(conversation);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return conversation;
    }

    public async Task<Conversation> JoinAsAgentAsync(
        Guid conversationId,
        string agentId,
        string agentName,
        CancellationToken cancellationToken = default)
    {
        var conversation = await _dbContext.Conversations
            .Include(item => item.Participants)
            .SingleOrDefaultAsync(item => item.Id == conversationId, cancellationToken);

        if (conversation is null)
        {
            throw new KeyNotFoundException($"Conversation '{conversationId}' was not found.");
        }

        if (conversation.Status == ConversationStatus.Closed)
        {
            throw new InvalidOperationException("An agent cannot join a closed conversation.");
        }

        var now = DateTime.UtcNow;
        conversation.Status = ConversationStatus.Active;
        conversation.UpdatedAt = now;

        var alreadyJoined = conversation.Participants.Any(participant =>
            participant.Role == ParticipantRole.Agent &&
            participant.UserId == agentId);
        if (!alreadyJoined)
        {
            conversation.Participants.Add(new Participant
            {
                Id = Guid.NewGuid(),
                ConversationId = conversation.Id,
                UserId = agentId.Trim(),
                UserName = agentName.Trim(),
                Role = ParticipantRole.Agent,
                JoinedAt = now
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return conversation;
    }

    public async Task<IReadOnlyList<Conversation>> GetAllAsync(
        ConversationStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Conversations.AsNoTracking();
        if (status.HasValue)
        {
            query = query.Where(conversation => conversation.Status == status.Value);
        }

        return await query
            .OrderByDescending(conversation => conversation.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<Conversation?> GetByIdAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Conversations
            .AsNoTracking()
            .Include(conversation => conversation.Participants)
            .SingleOrDefaultAsync(conversation => conversation.Id == conversationId, cancellationToken);
    }

    public async Task<(IReadOnlyList<Message> Items, int TotalCount)> GetMessagesAsync(
        Guid conversationId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page), "Page must be greater than zero.");
        }

        if (pageSize < 1 || pageSize > MaximumPageSize)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize), $"Page size must be between 1 and {MaximumPageSize}.");
        }

        var conversationExists = await _dbContext.Conversations
            .AnyAsync(conversation => conversation.Id == conversationId, cancellationToken);
        if (!conversationExists)
        {
            throw new KeyNotFoundException($"Conversation '{conversationId}' was not found.");
        }

        var messages = _dbContext.Messages
            .AsNoTracking()
            .Where(message => message.ConversationId == conversationId);

        var totalCount = await messages.CountAsync(cancellationToken);
        var skip = checked((page - 1) * pageSize);
        var items = await messages
            .OrderBy(message => message.SentAt)
            .ThenBy(message => message.Id)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<Conversation?> CloseAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default)
    {
        var conversation = await _dbContext.Conversations
            .SingleOrDefaultAsync(item => item.Id == conversationId, cancellationToken);
        if (conversation is null)
        {
            return null;
        }

        if (conversation.Status != ConversationStatus.Closed)
        {
            var now = DateTime.UtcNow;
            conversation.Status = ConversationStatus.Closed;
            conversation.ClosedAt = now;
            conversation.UpdatedAt = now;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return conversation;
    }
}
