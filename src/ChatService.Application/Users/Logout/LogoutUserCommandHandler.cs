using ChatService.Application.Abstractions.Auth;
using ChatService.Application.Abstractions.Data;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Users.Logout;

internal sealed class LogoutUserCommandHandler(
    IApplicationDbContext dbContext,
    IJwtService jwtService,
    TimeProvider timeProvider)
    : ICommandHandler<LogoutUserCommand>
{
    public async Task<Result> HandleAsync(LogoutUserCommand request, CancellationToken cancellationToken)
    {
        string tokenHash = jwtService.HashRefreshToken(request.RefreshToken);
        DateTime now = timeProvider.GetUtcNow().UtcDateTime;

        // An unknown or already revoked token is not an error: the caller ends up signed out either way,
        // and the response does not tell anyone whether a token exists.
        await dbContext.RefreshTokens
            .Where(token => token.TokenHash == tokenHash && token.RevokedOnUtc == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(token => token.RevokedOnUtc, now), cancellationToken);

        return Result.Success();
    }
}
