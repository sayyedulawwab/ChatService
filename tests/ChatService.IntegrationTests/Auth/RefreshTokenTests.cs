using System.Net;
using ChatService.Domain.Users;
using ChatService.Infrastructure;
using ChatService.Infrastructure.Auth;
using ChatService.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChatService.IntegrationTests.Auth;

public sealed class RefreshTokenTests(IntegrationTestFactory factory)
{
    [Fact]
    public async Task Refresh_ShouldRotateBothCookies_WhenRefreshCookieIsValid()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        string refreshToken = SetCookies.GetValue(await factory.LoginAsync(user), AuthCookieNames.RefreshToken);
        using HttpClient client = factory.CreateClientWithCookies(refreshToken: refreshToken);

        // Act
        HttpResponseMessage response = await client.PostAsync("/api/v1/auth/refresh", content: null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(string.IsNullOrEmpty(SetCookies.GetValue(response, AuthCookieNames.AccessToken)));
        Assert.NotEqual(refreshToken, SetCookies.GetValue(response, AuthCookieNames.RefreshToken));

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
        string firstToken = SetCookies.GetValue(await factory.LoginAsync(user), AuthCookieNames.RefreshToken);

        using HttpClient attacker = factory.CreateClientWithCookies(refreshToken: firstToken);
        HttpResponseMessage rotated = await attacker.PostAsync("/api/v1/auth/refresh", content: null, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, rotated.StatusCode);

        // Act: the first token, already rotated, is presented again.
        using HttpClient replay = factory.CreateClientWithCookies(refreshToken: firstToken);
        HttpResponseMessage response = await replay.PostAsync("/api/v1/auth/refresh", content: null, TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Unauthorized, UserErrors.InvalidRefreshToken.Name);
        Assert.Equal(string.Empty, SetCookies.GetValue(response, AuthCookieNames.RefreshToken));

        List<RefreshToken> stored = await StoredTokensAsync();
        Assert.All(stored, token => Assert.True(token.IsRevoked));
    }

    [Fact]
    public async Task Refresh_ShouldLetOnlyOneRequestWin_WhenTheSameTokenIsRefreshedConcurrently()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        string token = SetCookies.GetValue(await factory.LoginAsync(user), AuthCookieNames.RefreshToken);

        // Act
        HttpResponseMessage[] responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(async _ =>
        {
            using HttpClient client = factory.CreateClientWithCookies(refreshToken: token);

            return await client.PostAsync("/api/v1/auth/refresh", content: null, TestContext.Current.CancellationToken);
        }));

        // Assert
        Assert.True(responses.Count(response => response.StatusCode == HttpStatusCode.NoContent) <= 1);
        Assert.Contains(responses, response => response.StatusCode == HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_ShouldReturnUnauthorized_WhenNoCookieIsSent()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        using HttpClient client = factory.CreateClientWithoutCookieJar();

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
        using HttpClient client = factory.CreateClientWithCookies(refreshToken: "not-a-real-token");

        // Act
        HttpResponseMessage response = await client.PostAsync("/api/v1/auth/refresh", content: null, TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Unauthorized, UserErrors.InvalidRefreshToken.Name);
    }

    [Fact]
    public async Task Logout_ShouldRevokeTokenAndClearBothCookies()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        HttpResponseMessage login = await factory.LoginAsync(user);
        string accessToken = SetCookies.GetValue(login, AuthCookieNames.AccessToken);
        string refreshToken = SetCookies.GetValue(login, AuthCookieNames.RefreshToken);
        using HttpClient client = factory.CreateClientWithCookies(accessToken, refreshToken);

        // Act
        HttpResponseMessage response = await client.PostAsync("/api/v1/auth/logout", content: null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(string.Empty, SetCookies.GetValue(response, AuthCookieNames.AccessToken));
        Assert.Equal(string.Empty, SetCookies.GetValue(response, AuthCookieNames.RefreshToken));

        List<RefreshToken> stored = await StoredTokensAsync();
        Assert.All(stored, token => Assert.True(token.IsRevoked));

        HttpResponseMessage refresh = await client.PostAsync("/api/v1/auth/refresh", content: null, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    private Task<List<RefreshToken>> StoredTokensAsync() =>
        factory.ExecuteScopeAsync(services =>
            services.GetRequiredService<ApplicationDbContext>().RefreshTokens.AsNoTracking().ToListAsync());
}
