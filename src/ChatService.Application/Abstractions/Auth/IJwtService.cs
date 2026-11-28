using ChatService.Domain.Abstractions;

namespace ChatService.Application.Abstractions.Auth;

public interface IJwtService
{
    TimeSpan RefreshTokenLifetime { get; }

    // The name is in the token so the hub can show who is typing without a database read.
    Result<string> GetAccessToken(Guid userId, string email, string name);

    // 32 random bytes from the system's cryptographic generator, Base64Url encoded. Give it to the client once and store only its hash.
    string GenerateRefreshToken();

    // SHA-256 as lowercase hex. The token is already random, so a fast hash is enough (a password hash would only add cost).
    string HashRefreshToken(string refreshToken);
}
