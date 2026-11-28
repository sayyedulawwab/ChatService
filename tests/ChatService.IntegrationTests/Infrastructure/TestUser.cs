namespace ChatService.IntegrationTests.Infrastructure;

/// <summary>A registered user. <see cref="Client"/> signs in through the test scheme; auth tests use real cookies instead.</summary>
public sealed record TestUser(Guid Id, string Name, string Email, HttpClient Client);
