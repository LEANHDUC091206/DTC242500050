using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Mvc;
using SupportChat.API.Contracts;
using SupportChat.API.Hubs;
using SupportChat.API.Services;
using SupportChat.Domain.Entities;
using SupportChat.Domain.Enums;

namespace SupportChat.API.Controllers;

[ApiController]
[Route("conversations")]
public sealed class ConversationsController : ControllerBase
{
    private readonly IConversationService _conversationService;
    private readonly IHubContext<ChatHub> _chatHubContext;

    public ConversationsController(
        IConversationService conversationService,
        IHubContext<ChatHub> chatHubContext)
    {
        _conversationService = conversationService;
        _chatHubContext = chatHubContext;
    }

    [HttpPost]
    public async Task<ActionResult<ConversationDetailsResponse>> Create(
        CreateConversationRequest request,
        CancellationToken cancellationToken)
    {
        var conversation = await _conversationService.CreateAsync(
            request.Topic,
            request.CustomerId,
            request.CustomerName,
            cancellationToken);

        var response = ToDetailsResponse(conversation);
        return CreatedAtAction(nameof(GetById), new { id = conversation.Id }, response);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ConversationSummaryResponse>>> GetAll(
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        ConversationStatus? parsedStatus = null;
        if (status is not null)
        {
            if (!Enum.TryParse<ConversationStatus>(status, ignoreCase: true, out var value) ||
                !Enum.IsDefined(typeof(ConversationStatus), value))
            {
                return BadRequest("Status must be Waiting, Active, or Closed.");
            }

            parsedStatus = value;
        }

        var conversations = await _conversationService.GetAllAsync(parsedStatus, cancellationToken);
        return Ok(conversations.Select(ToSummaryResponse).ToArray());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ConversationDetailsResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var conversation = await _conversationService.GetByIdAsync(id, cancellationToken);
        return conversation is null
            ? NotFound()
            : Ok(ToDetailsResponse(conversation));
    }

    [HttpGet("{id:guid}/messages")]
    public async Task<ActionResult<PagedMessagesResponse>> GetMessages(
        Guid id,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var (items, totalCount) = await _conversationService.GetMessagesAsync(
                id,
                page,
                pageSize,
                cancellationToken);

            return Ok(new PagedMessagesResponse(
                items.Select(message => new MessageResponse(
                    message.Id,
                    message.ConversationId,
                    message.SenderId,
                    message.SenderRole,
                    message.Content,
                    message.SentAt)).ToArray(),
                page,
                pageSize,
                totalCount));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return BadRequest(exception.Message);
        }
        catch (OverflowException)
        {
            return BadRequest("The requested page is too large.");
        }
    }

    [HttpPost("{id:guid}/participants")]
    public async Task<ActionResult<ConversationDetailsResponse>> JoinAsAgent(
        Guid id,
        JoinConversationRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var conversation = await _conversationService.JoinAsAgentAsync(
                id,
                request.AgentId,
                request.AgentName,
                cancellationToken);
            return Ok(ToDetailsResponse(conversation));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conversation is closed",
                Detail = exception.Message
            });
        }
    }

    [HttpPost("{id:guid}/close")]
    public async Task<ActionResult<ConversationSummaryResponse>> Close(
        Guid id,
        CancellationToken cancellationToken)
    {
        var conversation = await _conversationService.CloseAsync(id, cancellationToken);
        if (conversation is null)
        {
            return NotFound();
        }

        var response = ToSummaryResponse(conversation);
        await _chatHubContext.Clients.Group(id.ToString()).SendAsync(
            "ConversationClosed",
            response,
            cancellationToken);
        return Ok(response);
    }

    private static ConversationSummaryResponse ToSummaryResponse(Conversation conversation)
    {
        return new ConversationSummaryResponse(
            conversation.Id,
            conversation.Topic,
            conversation.Status,
            conversation.CreatedAt,
            conversation.UpdatedAt,
            conversation.ClosedAt);
    }

    private static ConversationDetailsResponse ToDetailsResponse(Conversation conversation)
    {
        return new ConversationDetailsResponse(
            conversation.Id,
            conversation.Topic,
            conversation.Status,
            conversation.CreatedAt,
            conversation.UpdatedAt,
            conversation.ClosedAt,
            conversation.Participants
                .Select(participant => new ParticipantResponse(
                    participant.Id,
                    participant.UserId,
                    participant.UserName,
                    participant.Role,
                    participant.JoinedAt))
                .ToArray());
    }
}
