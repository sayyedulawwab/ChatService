using ChatService.Application.Abstractions.Auth;
using ChatService.Application.Abstractions.Data;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Users.Refresh;

internal sealed class RefreshAccessTokenCommandHandler(
    IApplicationDbContext dbContext,
    IJwtService jwtService,
    TimeProvider timeProvider)
    : ICommandHandler<RefreshAccessTokenCommand, AuthTokensResponse>
{
    public async Task<Result<AuthTokensResponse>> HandleAsync(RefreshAccessTokenCommand request, CancellationToken cancellationToken)
    {
        DateTime now = timeProvider.GetUtcNow().UtcDateTime;
        string tokenHash = jwtService.HashRefreshToken(request.RefreshToken);

        RefreshToken? stored = await dbContext.RefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

        if (stored is null)
        {
            return Result.Failure<AuthTokensResponse>(UserErrors.InvalidRefreshToken);
        }

        // A token that was already rotated or logged out is being used again: someone may have copied it.
        // Cut off every session of that user, so the thief's newer token stops working too.
        if (stored.IsRevoked)
        {
            await RevokeAllAsync(stored.UserId, now, cancellationToken);

            return Result.Failure<AuthTokensResponse>(UserErrors.InvalidRefreshToken);
        }

        if (stored.IsExpired(now))
        {
            return Result.Failure<AuthTokensResponse>(UserErrors.InvalidRefreshToken);
        }

        // Everything that can fail comes before the old token is revoked, so a failure leaves the session usable.
        User? user = await dbContext.Users.AsNoTracking().FirstOrDefaultAsync(user => user.Id == stored.UserId, cancellationToken);

        if (user is null)
        {
            return Result.Failure<AuthTokensResponse>(UserErrors.InvalidRefreshToken);
        }

        Result<string> accessToken = jwtService.GetAccessToken(user.Id.Value, user.Email.Value, user.Name.Value);

        if (accessToken.IsFailure)
        {
            return Result.Failure<AuthTokensResponse>(UserErrors.InvalidRefreshToken);
        }

        string refreshToken = jwtService.GenerateRefreshToken();
        DateTime refreshTokenExpiresOnUtc = now.Add(jwtService.RefreshTokenLifetime);

        // Revoking the old token and storing the new one commit together: the session is never left without a token.
        bool rotated = await dbContext.ExecuteInTransactionAsync(async ct =>
        {
            // The conditional update lets only one of two concurrent requests with the same token win.
            int revoked = await dbContext.RefreshTokens
                .Where(token => token.Id == stored.Id && token.RevokedOnUtc == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(token => token.RevokedOnUtc, now), ct);

            if (revoked == 0)
            {
                return false;
            }

            dbContext.RefreshTokens.Add(RefreshToken.Create(
                user.Id,
                jwtService.HashRefreshToken(refreshToken),
                now,
                refreshTokenExpiresOnUtc));

            await dbContext.SaveChangesAsync(ct);

            return true;
        }, cancellationToken);

        if (!rotated)
        {
            await RevokeAllAsync(stored.UserId, now, cancellationToken);

            return Result.Failure<AuthTokensResponse>(UserErrors.InvalidRefreshToken);
        }

        return new AuthTokensResponse(accessToken.Value, refreshToken, refreshTokenExpiresOnUtc);
    }

    private Task<int> RevokeAllAsync(UserId userId, DateTime now, CancellationToken cancellationToken)
    {
        return dbContext.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedOnUtc == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(token => token.RevokedOnUtc, now), cancellationToken);
    }
}
