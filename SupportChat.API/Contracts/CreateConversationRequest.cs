using System.ComponentModel.DataAnnotations;

namespace SupportChat.API.Contracts;

public sealed class CreateConversationRequest
{
    [Required]
    [StringLength(500, MinimumLength = 1)]
    public string Topic { get; init; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string CustomerId { get; init; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string CustomerName { get; init; } = string.Empty;
}
