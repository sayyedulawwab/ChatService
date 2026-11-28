using System.Text;
using ChatService.Application.Abstractions.Auth;
using ChatService.Application.Abstractions.Data;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Users.Login;

internal sealed class LoginUserCommandHandler(
    IApplicationDbContext dbContext,
    IAuthService authService,
    IJwtService jwtService,
    TimeProvider timeProvider)
    : ICommandHandler<LoginUserCommand, AuthTokensResponse>
{
    public async Task<Result<AuthTokensResponse>> HandleAsync(LoginUserCommand request, CancellationToken cancellationToken)
    {
        Result<Email> email = Email.Create(request.Email);

        // A password bcrypt would cut short can't be one we stored, and checking only its first 72 bytes would accept a wrong one.
        if (email.IsFailure || Encoding.UTF8.GetByteCount(request.Password) > IAuthService.MaxPasswordBytes)
        {
            return Result.Failure<AuthTokensResponse>(UserErrors.InvalidCredentials);
        }

        User? user = await dbContext.Users.FirstOrDefaultAsync(user => user.Email == email.Value, cancellationToken);

        if (user is null)
        {
            authService.VerifyAgainstDummyHash(request.Password);

            return Result.Failure<AuthTokensResponse>(UserErrors.InvalidCredentials);
        }

        if (!authService.VerifyPassword(request.Password, user.PasswordHash))
        {
            return Result.Failure<AuthTokensResponse>(UserErrors.InvalidCredentials);
        }

        if (authService.NeedsRehash(user.PasswordHash))
        {
            user.UpdatePasswordHash(authService.HashPassword(request.Password));
        }

        Result<string> accessToken = jwtService.GetAccessToken(user.Id.Value, user.Email.Value, user.Name.Value);

        if (accessToken.IsFailure)
        {
            return Result.Failure<AuthTokensResponse>(UserErrors.InvalidCredentials);
        }

        DateTime now = timeProvider.GetUtcNow().UtcDateTime;
        string refreshToken = jwtService.GenerateRefreshToken();
        DateTime refreshTokenExpiresOnUtc = now.Add(jwtService.RefreshTokenLifetime);

        dbContext.RefreshTokens.Add(RefreshToken.Create(
            user.Id,
            jwtService.HashRefreshToken(refreshToken),
            now,
            refreshTokenExpiresOnUtc));

        // Saves the refresh token and, when the work factor changed, the new password hash.
        await dbContext.SaveChangesAsync(cancellationToken);

        return new AuthTokensResponse(accessToken.Value, refreshToken, refreshTokenExpiresOnUtc);
    }
}
