namespace ChatService.API.Infrastructure;

/// <summary>
/// The refresh token travels only in this cookie. httpOnly: page scripts can't read it, so an XSS bug can't steal it.
/// SameSite=Strict: a request started by another site doesn't carry it. Path: only the auth endpoints receive it.
/// Secure: browsers still accept it on http://localhost during development.
/// </summary>
internal static class RefreshTokenCookie
{
    public const string Name = "chat_refresh_token";
    public const string Path = "/api/v1/auth";

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    public static void Write(HttpResponse response, string refreshToken, DateTime expiresOnUtc)
    {
        response.Cookies.Append(Name, refreshToken, Options(new DateTimeOffset(expiresOnUtc, TimeSpan.Zero)));
    }

    public static void Clear(HttpResponse response)
    {
        response.Cookies.Delete(Name, Options(expires: null));
    }

    private static CookieOptions Options(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = Path,
        Expires = expires,
        IsEssential = true
    };
}
