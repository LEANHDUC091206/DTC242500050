using Microsoft.AspNetCore.SignalR;
using SupportChat.API.Contracts;
using SupportChat.API.Messaging;
using SupportChat.API.Services;
using SupportChat.Domain.Enums;
using SupportChat.Domain.Events;

namespace SupportChat.API.Hubs;

public sealed class ChatHub : Hub
{
    private readonly RabbitMqProducer _producer;
    private readonly IConversationService _conversationService;

    public ChatHub(RabbitMqProducer producer, IConversationService conversationService)
    {
        _producer = producer;
        _conversationService = conversationService;
    }

    public async Task JoinConversation(
        Guid conversationId,
        string userId,
        string userName,
        string role)
    {
        var groupName = conversationId.ToString();
        if (role == nameof(ParticipantRole.Agent))
        {
            var conversation = await _conversationService.GetByIdAsync(
                conversationId,
                Context.ConnectionAborted);
            if (conversation is null)
            {
                throw new HubException("Conversation was not found.");
            }

            var statusWasWaiting = conversation.Status == ConversationStatus.Waiting;
            var joinedConversation = await _conversationService.JoinAsAgentAsync(
                conversationId,
                userId,
                userName,
                Context.ConnectionAborted);

            await Groups.AddToGroupAsync(Context.ConnectionId, groupName, Context.ConnectionAborted);

            if (statusWasWaiting)
            {
                await Clients.Group(groupName).SendAsync(
                    "ConversationStatusChanged",
                    new { ConversationId = conversationId, Status = joinedConversation.Status },
                    Context.ConnectionAborted);
            }

            await Clients.Group(groupName).SendAsync(
                "AgentJoined",
                new { UserId = userId, UserName = userName, Role = role },
                Context.ConnectionAborted);
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, groupName, Context.ConnectionAborted);
    }

    public async Task SendMessage(
        Guid conversationId,
        string senderId,
        string senderRole,
        string content)
    {
        var conversation = await _conversationService.GetByIdAsync(
            conversationId,
            Context.ConnectionAborted);
        if (conversation is null)
        {
            throw new HubException("Conversation was not found.");
        }

        if (conversation.Status == ConversationStatus.Closed)
        {
            throw new HubException("Conversation is closed.");
        }

        if (!Enum.TryParse<ParticipantRole>(senderRole, ignoreCase: true, out var parsedSenderRole) ||
            !Enum.IsDefined(typeof(ParticipantRole), parsedSenderRole))
        {
            throw new HubException("Sender role is invalid.");
        }

        var message = new MessageDto(
            Guid.NewGuid(),
            conversationId,
            senderId,
            parsedSenderRole,
            content,
            DateTime.UtcNow);

        _producer.Publish(new ChatMessageReceivedEvent(
            message.Id,
            message.ConversationId,
            message.SenderId,
            message.SenderRole,
            message.Content,
            message.SentAt));

        await Clients.Group(conversationId.ToString()).SendAsync(
            "ReceiveMessage",
            message,
            Context.ConnectionAborted);
    }

    public Task LeaveConversation(Guid conversationId)
    {
        return Groups.RemoveFromGroupAsync(
            Context.ConnectionId,
            conversationId.ToString(),
            Context.ConnectionAborted);
    }
}
