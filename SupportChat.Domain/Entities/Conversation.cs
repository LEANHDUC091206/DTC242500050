using SupportChat.Domain.Enums;

namespace SupportChat.Domain.Entities;

public class Conversation
{
    public Guid Id { get; set; }
    public string Topic { get; set; } = string.Empty;
    public ConversationStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }

    public ICollection<Participant> Participants { get; set; } = new List<Participant>();
    public ICollection<Message> Messages { get; set; } = new List<Message>();
}
