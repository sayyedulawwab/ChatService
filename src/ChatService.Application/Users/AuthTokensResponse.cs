namespace ChatService.Application.Users;

// Returned by login and refresh. The API puts the refresh token in an httpOnly cookie and sends only the
// access token in the body. The refresh token appears here once; only its hash is stored.
public sealed record AuthTokensResponse(string AccessToken, string RefreshToken, DateTime RefreshTokenExpiresOnUtc);
