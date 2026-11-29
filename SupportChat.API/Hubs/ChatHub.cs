using Microsoft.AspNetCore.SignalR;
using SupportChat.API.Messaging;
using SupportChat.Domain.DTOs;
using SupportChat.Domain.Events;

namespace SupportChat.API.Hubs;

public class ChatHub : Hub
{
    private readonly RabbitMqProducer _producer;

    public ChatHub(RabbitMqProducer producer)
    {
        _producer = producer;
    }

    public async Task SendMessage(SendMessageRequest request)
    {
        var message = new ChatMessageReceivedEvent(
            Guid.NewGuid(),
            request.ConversationId,
            request.SenderId,
            request.SenderRole,
            request.Content,
            DateTime.UtcNow);

        _producer.Publish(message);
        await Clients.Group(request.ConversationId.ToString()).SendAsync("ReceiveMessage", message);
    }

    public async Task JoinConversation(Guid conversationId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, conversationId.ToString());
    }
}
