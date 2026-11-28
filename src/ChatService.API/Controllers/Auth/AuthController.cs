using Asp.Versioning;
using ChatService.API.Extensions;
using ChatService.API.Infrastructure;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Application.Users;
using ChatService.Application.Users.Login;
using ChatService.Application.Users.Logout;
using ChatService.Application.Users.Refresh;
using ChatService.Application.Users.Register;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Users;
using ChatService.Infrastructure.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ChatService.API.Controllers.Auth;

[Route("api/v{v:apiVersion}/auth")]
[ApiController]
public class AuthController() : ControllerBase
{
    [MapToApiVersion(1)]
    [HttpPost("register")]
    [EnableRateLimiting(CredentialsRateLimitOptions.PolicyName)]
    [ProducesResponseType<IdResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Register(
        RegisterUserRequest request,
        ICommandHandler<RegisterUserCommand, Guid> handler,
        CancellationToken cancellationToken)
    {
        var command = new RegisterUserCommand(request.Name, request.Email, request.Password);

        Result<Guid> result = await handler.HandleAsync(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        return Ok(new IdResponse(result.Value));
    }

    [MapToApiVersion(1)]
    [HttpPost("login")]
    [EnableRateLimiting(CredentialsRateLimitOptions.PolicyName)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Login(
        LoginUserRequest request,
        ICommandHandler<LoginUserCommand, AuthTokensResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new LoginUserCommand(request.Email, request.Password);

        Result<AuthTokensResponse> result = await handler.HandleAsync(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        // The tokens go only into HttpOnly cookies, never into the body, so page scripts never see them.
        AuthCookies.Append(Response, result.Value);

        return NoContent();
    }

    [MapToApiVersion(1)]
    [HttpPost("refresh")]
    [EnableRateLimiting(TokensRateLimitOptions.PolicyName)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Refresh(
        ICommandHandler<RefreshAccessTokenCommand, AuthTokensResponse> handler,
        CancellationToken cancellationToken)
    {
        string? refreshToken = Request.Cookies[AuthCookieNames.RefreshToken];

        if (string.IsNullOrEmpty(refreshToken))
        {
            return UserErrors.InvalidRefreshToken.ToActionResult();
        }

        var command = new RefreshAccessTokenCommand(refreshToken);

        Result<AuthTokensResponse> result = await handler.HandleAsync(command, cancellationToken);

        if (result.IsFailure)
        {
            // The token is useless now (unknown, expired or revoked), so the browser drops both cookies.
            AuthCookies.Delete(Response);

            return result.Error.ToActionResult();
        }

        AuthCookies.Append(Response, result.Value);

        return NoContent();
    }

    [MapToApiVersion(1)]
    [HttpPost("logout")]
    [EnableRateLimiting(TokensRateLimitOptions.PolicyName)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(
        ICommandHandler<LogoutUserCommand> handler,
        CancellationToken cancellationToken)
    {
        string? refreshToken = Request.Cookies[AuthCookieNames.RefreshToken];

        // The cookies are cleared even when there is no token to revoke or the request fails.
        AuthCookies.Delete(Response);

        if (string.IsNullOrEmpty(refreshToken))
        {
            return NoContent();
        }

        var command = new LogoutUserCommand(refreshToken);

        Result result = await handler.HandleAsync(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        return NoContent();
    }
}
