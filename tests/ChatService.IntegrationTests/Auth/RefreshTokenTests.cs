using System.Net;
using System.Net.Http.Json;
using ChatService.Application.Users;
using ChatService.Domain.Users;
using ChatService.Infrastructure;
using ChatService.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChatService.IntegrationTests.Auth;

public sealed class RefreshTokenTests(IntegrationTestFactory factory)
{
    private const string CookieName = "chat_refresh_token";

    [Fact]
    public async Task Refresh_ShouldRotateCookieAndReturnNewAccessToken_WhenCookieIsValid()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");

        // Act
        HttpResponseMessage response = await user.Client.PostAsync("/api/v1/auth/refresh", content: null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        AccessTokenResponse? tokens = await response.Content.ReadFromJsonAsync<AccessTokenResponse>(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(tokens?.AccessToken));

        List<RefreshToken> stored = await StoredTokensAsync();
        Assert.Equal(2, stored.Count);
        Assert.Single(stored, token => token.IsRevoked);
        Assert.Single(stored, token => !token.IsRevoked);
    }

    [Fact]
    public async Task Refresh_ShouldRevokeEveryTokenOfTheUser_WhenARotatedTokenIsUsedAgain()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        string firstToken = CookieFrom(await LoginAsync(user));

        using HttpClient attacker = ClientWithCookie(firstToken);
        HttpResponseMessage rotated = await attacker.PostAsync("/api/v1/auth/refresh", content: null, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);

        // Act: the first token, already rotated, is presented again.
        using HttpClient replay = ClientWithCookie(firstToken);
        HttpResponseMessage response = await replay.PostAsync("/api/v1/auth/refresh", content: null, TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Unauthorized, UserErrors.InvalidRefreshToken.Name);

        List<RefreshToken> stored = await StoredTokensAsync();
        Assert.All(stored, token => Assert.True(token.IsRevoked));
    }

    [Fact]
    public async Task Refresh_ShouldLetOnlyOneRequestWin_WhenTheSameTokenIsRefreshedConcurrently()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        string token = CookieFrom(await LoginAsync(user));

        // Act
        HttpResponseMessage[] responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(async _ =>
        {
            using HttpClient client = ClientWithCookie(token);

            return await client.PostAsync("/api/v1/auth/refresh", content: null, TestContext.Current.CancellationToken);
        }));

        // Assert
        Assert.True(responses.Count(response => response.StatusCode == HttpStatusCode.OK) <= 1);
        Assert.Contains(responses, response => response.StatusCode == HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_ShouldReturnUnauthorized_WhenNoCookieIsSent()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        using HttpClient client = factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.PostAsync("/api/v1/auth/refresh", content: null, TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Unauthorized, UserErrors.InvalidRefreshToken.Name);
    }

    [Fact]
    public async Task Refresh_ShouldReturnUnauthorized_WhenTokenIsUnknown()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        using HttpClient client = ClientWithCookie("not-a-real-token");

        // Act
        HttpResponseMessage response = await client.PostAsync("/api/v1/auth/refresh", content: null, TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Unauthorized, UserErrors.InvalidRefreshToken.Name);
    }

    [Fact]
    public async Task Logout_ShouldRevokeTokenAndClearCookie()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");

        // Act
        HttpResponseMessage response = await user.Client.PostAsync("/api/v1/auth/logout", content: null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), cookie => cookie.StartsWith($"{CookieName}=;", StringComparison.Ordinal));

        List<RefreshToken> stored = await StoredTokensAsync();
        Assert.All(stored, token => Assert.True(token.IsRevoked));

        HttpResponseMessage refresh = await user.Client.PostAsync("/api/v1/auth/refresh", content: null, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    private static string CookieFrom(HttpResponseMessage response)
    {
        string header = response.Headers.GetValues("Set-Cookie").Single(cookie => cookie.StartsWith(CookieName + "=", StringComparison.Ordinal));

        return header[(CookieName.Length + 1)..header.IndexOf(';', StringComparison.Ordinal)];
    }

    private async Task<HttpResponseMessage> LoginAsync(TestUser user)
    {
        using HttpClient client = factory.CreateClient(new() { BaseAddress = factory.ClientOptions.BaseAddress, HandleCookies = false });

        return await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new API.Controllers.Auth.LoginUserRequest(user.Email, IntegrationTestFactory.Password),
            TestContext.Current.CancellationToken);
    }

    // A client with no cookie jar that sends exactly this token, the way a copied cookie would be replayed.
    private HttpClient ClientWithCookie(string refreshToken)
    {
        HttpClient client = factory.CreateClient(new() { BaseAddress = factory.ClientOptions.BaseAddress, HandleCookies = false });

        client.DefaultRequestHeaders.Add("Cookie", $"{CookieName}={refreshToken}");

        return client;
    }

    private Task<List<RefreshToken>> StoredTokensAsync() =>
        factory.ExecuteScopeAsync(services =>
            services.GetRequiredService<ApplicationDbContext>().RefreshTokens.AsNoTracking().ToListAsync());
}
