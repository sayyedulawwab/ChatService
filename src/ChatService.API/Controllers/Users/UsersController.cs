using Asp.Versioning;
using ChatService.API.Extensions;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Application.Users;
using ChatService.Application.Users.GetCurrentUser;
using ChatService.Application.Users.SearchUsers;
using ChatService.Domain.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatService.API.Controllers.Users;

[Route("api/v{v:apiVersion}/users")]
[ApiController]
[Authorize]
public class UsersController() : ControllerBase
{
    [MapToApiVersion(1)]
    [HttpGet("me")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCurrentUser(
        IQueryHandler<GetCurrentUserQuery, UserResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<UserResponse> result = await handler.HandleAsync(new GetCurrentUserQuery(User.GetUserId()), cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        return Ok(result.Value);
    }

    /// <summary>Other users whose name contains <paramref name="search"/>; the caller is left out.</summary>
    [MapToApiVersion(1)]
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<UserResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchUsers(
        [FromQuery] string? search,
        IQueryHandler<SearchUsersQuery, IReadOnlyList<UserResponse>> handler,
        CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<UserResponse>> result = await handler.HandleAsync(new SearchUsersQuery(search, User.GetUserId()), cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        return Ok(result.Value);
    }
}
