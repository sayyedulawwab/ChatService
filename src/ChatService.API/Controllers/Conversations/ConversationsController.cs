using Asp.Versioning;
using ChatService.API.Extensions;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Application.Conversations;
using ChatService.Application.Conversations.GetDirectConversations;
using ChatService.Application.Conversations.GetDirectMessages;
using ChatService.Domain.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatService.API.Controllers.Conversations;

[Route("api/v{v:apiVersion}/conversations")]
[ApiController]
[Authorize]
public class ConversationsController() : ControllerBase
{
    [MapToApiVersion(1)]
    [HttpGet("direct")]
    [ProducesResponseType<IReadOnlyList<DirectConversationResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDirectConversations(
        IQueryHandler<GetDirectConversationsQuery, IReadOnlyList<DirectConversationResponse>> handler,
        CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<DirectConversationResponse>> result = await handler.HandleAsync(new GetDirectConversationsQuery(User.GetUserId()), cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        return Ok(result.Value);
    }

    /// <summary>Page 1 is the newest messages; each page is oldest first.</summary>
    [MapToApiVersion(1)]
    [HttpGet("direct/{userId:guid}/messages")]
    [ProducesResponseType<MessagePageResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDirectMessages(
        Guid userId,
        IQueryHandler<GetDirectMessagesQuery, MessagePageResponse> handler,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = new GetDirectMessagesQuery(User.GetUserId(), userId, page, pageSize);

        Result<MessagePageResponse> result = await handler.HandleAsync(query, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        return Ok(result.Value);
    }
}
