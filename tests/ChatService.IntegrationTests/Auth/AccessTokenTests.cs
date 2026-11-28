using System.Net;
using System.Net.Http.Headers;
using ChatService.Infrastructure.Auth;
using ChatService.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.SignalR.Client;

namespace ChatService.IntegrationTests.Auth;

public sealed class AccessTokenTests(IntegrationTestFactory factory)
{
    [Fact]
    public async Task GetRooms_ShouldReturnUnauthorized_WhenNoTokenIsSent()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        using HttpClient client = factory.CreateClientWithoutCookieJar();

        // Act
        HttpResponseMessage response = await client.GetAsync("/api/v1/rooms", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUser_ShouldReturnUnauthorized_WhenTokenSignatureIsWrong()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        string accessToken = SetCookies.GetValue(await factory.LoginAsync(user), AuthCookieNames.AccessToken);
        using HttpClient client = factory.CreateClientWithCookies(WithForgedSignature(accessToken));

        // Act
        HttpResponseMessage response = await client.GetAsync("/api/v1/users/me", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUser_ShouldReturnUnauthorized_WhenTokenIsSentAsBearerHeader()
    {
        // Arrange: the API reads the token from its cookie only.
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        string accessToken = SetCookies.GetValue(await factory.LoginAsync(user), AuthCookieNames.AccessToken);
        using HttpClient client = factory.CreateClientWithoutCookieJar();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // Act
        HttpResponseMessage response = await client.GetAsync("/api/v1/users/me", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ConnectToHub_ShouldSucceed_WhenAccessTokenCookieIsValid()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        string accessToken = SetCookies.GetValue(await factory.LoginAsync(user), AuthCookieNames.AccessToken);
        await using HubConnection connection = factory.CreateHubConnection(accessToken);

        // Act
        await connection.StartAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HubConnectionState.Connected, connection.State);
    }

    [Fact]
    public async Task ConnectToHub_ShouldFail_WhenTokenSignatureIsWrong()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        string accessToken = SetCookies.GetValue(await factory.LoginAsync(user), AuthCookieNames.AccessToken);
        await using HubConnection connection = factory.CreateHubConnection(WithForgedSignature(accessToken));

        // Act
        Exception error = await Assert.ThrowsAnyAsync<Exception>(() => connection.StartAsync(TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("401", error.Message, StringComparison.Ordinal);
    }

    // Keeps the header and claims but replaces the signature, as a token edited by hand would be.
    private static string WithForgedSignature(string token) =>
        $"{token[..token.LastIndexOf('.')]}.{Convert.ToBase64String(new byte[32]).TrimEnd('=').Replace('+', '-').Replace('/', '_')}";
}
