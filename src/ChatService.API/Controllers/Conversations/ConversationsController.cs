using ChatService.API.Extensions;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Application.Conversations;
using ChatService.Application.Conversations.GetDirectConversations;
using ChatService.Application.Conversations.GetDirectMessages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatService.API.Controllers.Conversations;
[Route("api/conversations")]
[ApiController]
[Authorize]
public class ConversationsController : ControllerBase
{
    [HttpGet("direct")]
    public async Task<IActionResult> GetDirectConversations(IQueryHandler<GetDirectConversationsQuery, List<DirectConversationResponse>> handler, CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new GetDirectConversationsQuery(User.GetUserId()), cancellationToken);

        return result.IsFailure ? result.Error.ToActionResult() : Ok(result.Value);
    }

    [HttpGet("direct/{userId:long}/messages")]
    public async Task<IActionResult> GetDirectMessages(
        long userId,
        IQueryHandler<GetDirectMessagesQuery, MessagePageResponse> handler,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var result = await handler.Handle(new GetDirectMessagesQuery(User.GetUserId(), userId, page, pageSize), cancellationToken);

        return result.IsFailure ? result.Error.ToActionResult() : Ok(result.Value);
    }
}
