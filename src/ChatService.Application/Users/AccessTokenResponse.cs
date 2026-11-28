namespace ChatService.Application.Users;

// The body of login and refresh. The refresh token goes in a cookie, never in the body.
public sealed record AccessTokenResponse(string AccessToken);
