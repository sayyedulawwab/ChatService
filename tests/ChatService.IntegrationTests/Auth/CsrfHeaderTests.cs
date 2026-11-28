using System.Net;
using System.Net.Http.Json;
using ChatService.API.Controllers.Auth;
using ChatService.API.Controllers.Rooms;
using ChatService.Infrastructure;
using ChatService.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChatService.IntegrationTests.Auth;

public sealed class CsrfHeaderTests(IntegrationTestFactory factory)
{
    [Fact]
    public async Task CreateRoom_ShouldReturnForbidden_WhenTheCsrfHeaderIsMissing()
    {
        // Arrange: a signed-in user, as a forged request from another site would arrive with the cookies.
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        user.Client.DefaultRequestHeaders.Remove(IntegrationTestFactory.CsrfHeaderName);

        // Act
        HttpResponseMessage response = await user.Client.PostAsJsonAsync(
            "/api/v1/rooms", new CreateRoomRequest("General", null), TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Forbidden, "Request.MissingCsrfHeader");
        Assert.Equal(0, await factory.ExecuteScopeAsync(services => services.GetRequiredService<ApplicationDbContext>().Rooms.CountAsync()));
    }

    [Fact]
    public async Task Login_ShouldReturnForbidden_WhenTheCsrfHeaderIsMissing()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        using HttpClient client = factory.CreateClientWithoutCookieJar();
        client.DefaultRequestHeaders.Remove(IntegrationTestFactory.CsrfHeaderName);

        // Act
        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/v1/auth/login", new LoginUserRequest("nobody@example.com", IntegrationTestFactory.Password), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetRooms_ShouldNotNeedTheCsrfHeader()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        user.Client.DefaultRequestHeaders.Remove(IntegrationTestFactory.CsrfHeaderName);

        // Act
        HttpResponseMessage response = await user.Client.GetAsync("/api/v1/rooms", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ConnectToHub_ShouldReturnForbidden_WhenOriginIsNotTheChatClient()
    {
        // Arrange: a page on another origin (for example a sibling subdomain) negotiating with the user's cookies.
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/chat/negotiate?negotiateVersion=1");
        request.Headers.Add("Origin", "https://evil.example.com");

        // Act
        HttpResponseMessage response = await user.Client.SendAsync(request, TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Forbidden, "Request.OriginNotAllowed");
    }

    [Fact]
    public async Task ConnectToHub_ShouldNegotiate_WhenOriginIsTheChatClient()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/chat/negotiate?negotiateVersion=1");
        request.Headers.Add("Origin", "http://localhost:5173");

        // Act
        HttpResponseMessage response = await user.Client.SendAsync(request, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
