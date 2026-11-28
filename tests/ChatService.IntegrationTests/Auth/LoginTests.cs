using System.Net;
using System.Net.Http.Json;
using ChatService.API.Controllers.Auth;
using ChatService.Application.Users;
using ChatService.Domain.Users;
using ChatService.Infrastructure.Auth;
using ChatService.IntegrationTests.Infrastructure;
using Microsoft.Net.Http.Headers;

namespace ChatService.IntegrationTests.Auth;

public sealed class LoginTests(IntegrationTestFactory factory)
{
    [Fact]
    public async Task Login_ShouldSetBothTokensAsHttpOnlyCookiesWithNoBody_WhenCredentialsAreValid()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");

        // Act
        HttpResponseMessage response = await factory.LoginAsync(user);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        SetCookieHeaderValue access = SetCookies.Find(response, AuthCookieNames.AccessToken)!;
        SetCookieHeaderValue refresh = SetCookies.Find(response, AuthCookieNames.RefreshToken)!;

        Assert.All([access, refresh], cookie =>
        {
            Assert.True(cookie.HttpOnly);
            Assert.True(cookie.Secure);
            Assert.Equal(SameSiteMode.Strict, cookie.SameSite);
        });
        Assert.Equal("/", access.Path.ToString());
        Assert.Null(access.Expires);
        Assert.Equal(AuthCookieNames.RefreshTokenPath, refresh.Path.ToString());
        Assert.NotNull(refresh.Expires);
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
    public async Task GetCurrentUser_ShouldReturnTheTokenOwner_WhenAccessTokenCookieIsValid()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        string accessToken = SetCookies.GetValue(await factory.LoginAsync(user), AuthCookieNames.AccessToken);
        using HttpClient client = factory.CreateClientWithCookies(accessToken);

        // Act
        UserResponse? me = await client.GetFromJsonAsync<UserResponse>("/api/v1/users/me", TestContext.Current.CancellationToken);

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
