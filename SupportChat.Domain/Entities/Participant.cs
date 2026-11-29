using SupportChat.Domain.Enums;

namespace SupportChat.Domain.Entities;

public class Participant
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public ParticipantRole Role { get; set; }
    public DateTime JoinedAt { get; set; }

    public Conversation Conversation { get; set; } = null!;
}
