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
    [ProducesResponseType<AccessTokenResponse>(StatusCodes.Status200OK)]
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

        RefreshTokenCookie.Write(Response, result.Value.RefreshToken, result.Value.RefreshTokenExpiresOnUtc);

        return Ok(new AccessTokenResponse(result.Value.AccessToken));
    }

    /// <summary>Rotates the refresh token in the cookie and returns a new access token.</summary>
    [MapToApiVersion(1)]
    [HttpPost("refresh")]
    [EnableRateLimiting(TokensRateLimitOptions.PolicyName)]
    [ProducesResponseType<AccessTokenResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Refresh(
        ICommandHandler<RefreshAccessTokenCommand, AuthTokensResponse> handler,
        CancellationToken cancellationToken)
    {
        string? refreshToken = RefreshTokenCookie.Read(Request);

        // No cookie means not signed in, which is a 401 like any other unusable token, not a 400.
        if (string.IsNullOrEmpty(refreshToken))
        {
            return UserErrors.InvalidRefreshToken.ToActionResult();
        }

        Result<AuthTokensResponse> result = await handler.HandleAsync(new RefreshAccessTokenCommand(refreshToken), cancellationToken);

        if (result.IsFailure)
        {
            // The token can never work again, so the browser can stop sending it.
            RefreshTokenCookie.Clear(Response);

            return result.Error.ToActionResult();
        }

        RefreshTokenCookie.Write(Response, result.Value.RefreshToken, result.Value.RefreshTokenExpiresOnUtc);

        return Ok(new AccessTokenResponse(result.Value.AccessToken));
    }

    /// <summary>Revokes the refresh token in the cookie and clears the cookie. Always succeeds.</summary>
    [MapToApiVersion(1)]
    [HttpPost("logout")]
    [EnableRateLimiting(TokensRateLimitOptions.PolicyName)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(
        ICommandHandler<LogoutUserCommand> handler,
        CancellationToken cancellationToken)
    {
        string? refreshToken = RefreshTokenCookie.Read(Request);

        if (!string.IsNullOrEmpty(refreshToken))
        {
            Result result = await handler.HandleAsync(new LogoutUserCommand(refreshToken), cancellationToken);

            if (result.IsFailure)
            {
                return result.Error.ToActionResult();
            }
        }

        RefreshTokenCookie.Clear(Response);

        return NoContent();
    }
}
