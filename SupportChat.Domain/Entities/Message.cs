using SupportChat.Domain.Enums;

namespace SupportChat.Domain.Entities;

public class Message
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }
    public string SenderId { get; set; } = string.Empty;
    public ParticipantRole SenderRole { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }

    public Conversation Conversation { get; set; } = null!;
}
