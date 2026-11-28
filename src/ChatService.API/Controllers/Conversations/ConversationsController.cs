using ChatService.Application.Abstractions.Messaging;
using ChatService.Application.Conversations;
using ChatService.Application.Conversations.CreateConversation;
using ChatService.Application.Conversations.GetConversationByRoomId;
using ChatService.API.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatService.API.Controllers.Conversations;
[Route("api/conversations")]
[ApiController]
[Authorize]
public class ConversationsController : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateConversation(CreateConversationRequest request, ICommandHandler<CreateConversationCommand, string> handler, CancellationToken cancellationToken)
    {
        var command = new CreateConversationCommand(
            request.roomId,
            request.participants);

        var result = await handler.Handle(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        return Ok(result.Value);
    }

    [HttpGet("{roomId}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetConversation(long roomId, [FromQuery] int page, [FromQuery] int pageSize, IQueryHandler<GetConversationByRoomIdQuery, ConversationResponse> handler, CancellationToken cancellationToken)
    {
        var query = new GetConversationByRoomIdQuery(roomId, page, pageSize);

        var result = await handler.Handle(query, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        return Ok(result.Value);
    }

}
