namespace ChatService.IntegrationTests.Infrastructure;

/// <summary>A registered, signed-in user. <see cref="Client"/> sends the access token and keeps the refresh-token cookie.</summary>
public sealed record TestUser(Guid Id, string Name, string Email, string AccessToken, HttpClient Client);
