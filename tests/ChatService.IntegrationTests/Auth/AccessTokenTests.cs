using System.Net;
using System.Net.Http.Headers;
using ChatService.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.SignalR.Client;

namespace ChatService.IntegrationTests.Auth;

public sealed class AccessTokenTests(IntegrationTestFactory factory)
{
    [Fact]
    public async Task GetRooms_ShouldReturnUnauthorizedProblem_WhenNoTokenIsSent()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        using HttpClient client = factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.GetAsync("/api/v1/rooms", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetCurrentUser_ShouldReturnUnauthorized_WhenTokenSignatureIsWrong()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        using HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", WithForgedSignature(user.AccessToken));

        // Act
        HttpResponseMessage response = await client.GetAsync("/api/v1/users/me", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUser_ShouldReturnUnauthorized_WhenTokenIsOnlyInTheQueryString()
    {
        // Arrange: the query-string token is accepted on the hub path only.
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        using HttpClient client = factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.GetAsync(
            $"/api/v1/users/me?access_token={Uri.EscapeDataString(user.AccessToken)}",
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ConnectToHub_ShouldFail_WhenTokenSignatureIsWrong()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        await using HubConnection connection = factory.CreateHubConnection(WithForgedSignature(user.AccessToken));

        // Act
        Exception error = await Assert.ThrowsAnyAsync<Exception>(() => connection.StartAsync(TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("401", error.Message, StringComparison.Ordinal);
    }

    // Keeps the header and claims but replaces the signature, as a token edited by hand would be.
    private static string WithForgedSignature(string token) =>
        $"{token[..token.LastIndexOf('.')]}.{Convert.ToBase64String(new byte[32]).TrimEnd('=').Replace('+', '-').Replace('/', '_')}";
}
