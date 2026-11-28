using System.Net;
using System.Net.Http.Json;
using ChatService.API.Controllers.Auth;
using ChatService.Application.Users;
using ChatService.Domain.Users;
using ChatService.IntegrationTests.Infrastructure;

namespace ChatService.IntegrationTests.Auth;

public sealed class LoginTests(IntegrationTestFactory factory)
{
    [Fact]
    public async Task Login_ShouldReturnAccessTokenAndSetRefreshCookieOnly_WhenCredentialsAreValid()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        using HttpClient client = factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginUserRequest(user.Email, IntegrationTestFactory.Password),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        AccessTokenResponse? tokens = await response.Content.ReadFromJsonAsync<AccessTokenResponse>(TestContext.Current.CancellationToken);

        Assert.False(string.IsNullOrEmpty(tokens?.AccessToken));
        Assert.DoesNotContain("refresh", body, StringComparison.OrdinalIgnoreCase);

        string cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));

        Assert.StartsWith("chat_refresh_token=", cookie, StringComparison.Ordinal);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/v1/auth", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_ShouldReturnInvalidCredentials_WhenPasswordIsWrong()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        using HttpClient client = factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginUserRequest(user.Email, "wrong-password"),
            TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Unauthorized, UserErrors.InvalidCredentials.Name);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Login_ShouldReturnTheSameError_WhenEmailIsUnknown()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        using HttpClient client = factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginUserRequest("nobody@example.com", IntegrationTestFactory.Password),
            TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Unauthorized, UserErrors.InvalidCredentials.Name);
    }

    [Fact]
    public async Task GetCurrentUser_ShouldReturnTheTokenOwner_WhenBearerTokenIsValid()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");

        // Act
        UserResponse? me = await user.Client.GetFromJsonAsync<UserResponse>("/api/v1/users/me", TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(me);
        Assert.Equal(user.Id, me.Id);
        Assert.Equal("Jane", me.Name);
    }

    [Fact]
    public async Task GetCurrentUser_ShouldReturnUnauthorized_WhenNoTokenIsSent()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        using HttpClient client = factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.GetAsync("/api/v1/users/me", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
