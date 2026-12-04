using System.ComponentModel.DataAnnotations;

namespace SupportChat.API.Contracts;

public sealed class JoinConversationRequest
{
    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string AgentId { get; init; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string AgentName { get; init; } = string.Empty;
}
