using ChatService.Domain.Abstractions;

namespace ChatService.Domain.Users;

// Only the SHA-256 hash of the token is stored. The token itself goes to the client once, in an httpOnly cookie.
// Revoking happens in the database with a conditional update, so two requests can't both revoke the same token.
public sealed class RefreshToken : Entity<RefreshTokenId>
{
    private RefreshToken(RefreshTokenId id, UserId userId, string tokenHash, DateTime createdOnUtc, DateTime expiresOnUtc)
        : base(id)
    {
        UserId = userId;
        TokenHash = tokenHash;
        CreatedOnUtc = createdOnUtc;
        ExpiresOnUtc = expiresOnUtc;
    }

    public UserId UserId { get; private set; }
    public string TokenHash { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public DateTime ExpiresOnUtc { get; private set; }
    // Set only in the database (ExecuteUpdate); EF Core fills it through the backing field when it loads the row.
    public DateTime? RevokedOnUtc { get; }

    public bool IsRevoked => RevokedOnUtc is not null;

    public static RefreshToken Create(UserId userId, string tokenHash, DateTime createdOnUtc, DateTime expiresOnUtc)
    {
        return new RefreshToken(RefreshTokenId.New(), userId, tokenHash, createdOnUtc, expiresOnUtc);
    }

    public bool IsExpired(DateTime utcNow)
    {
        return ExpiresOnUtc <= utcNow;
    }
}
