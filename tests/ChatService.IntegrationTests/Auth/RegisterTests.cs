using System.Net;
using System.Net.Http.Json;
using ChatService.API.Controllers.Auth;
using ChatService.Domain.Users;
using ChatService.Infrastructure;
using ChatService.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChatService.IntegrationTests.Auth;

public sealed class RegisterTests(IntegrationTestFactory factory)
{
    [Fact]
    public async Task Register_ShouldStoreUserWithLowercaseEmailAndBcryptHash_WhenRequestIsValid()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        using HttpClient client = factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterUserRequest("Jane", "Jane@Example.com", IntegrationTestFactory.Password),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        User? user = await factory.ExecuteScopeAsync(services =>
            services.GetRequiredService<ApplicationDbContext>().Users.AsNoTracking().FirstOrDefaultAsync());

        Assert.NotNull(user);
        Assert.Equal("jane@example.com", user.Email.Value);
        Assert.StartsWith("$2", user.PasswordHash, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Register_ShouldReturnConflict_WhenEmailDiffersOnlyInCase()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        await factory.CreateUserAsync("Jane");
        using HttpClient client = factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterUserRequest("Other Jane", "JANE@example.com", IntegrationTestFactory.Password),
            TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, UserErrors.AlreadyExists.Name);
    }

    [Fact]
    public async Task Register_ShouldReturnBadRequest_WhenPasswordIsTooShort()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        using HttpClient client = factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterUserRequest("Jane", "jane@example.com", "short"),
            TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Validation.General");

        bool anyUser = await factory.ExecuteScopeAsync(services =>
            services.GetRequiredService<ApplicationDbContext>().Users.AnyAsync());

        Assert.False(anyUser);
    }

    [Fact]
    public async Task Register_ShouldStoreOneUser_WhenTheSameEmailRegistersConcurrently()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        using HttpClient client = factory.CreateClient();
        var request = new RegisterUserRequest("Jane", "jane@example.com", IntegrationTestFactory.Password);

        // Act
        HttpResponseMessage[] responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            client.PostAsJsonAsync("/api/v1/auth/register", request, TestContext.Current.CancellationToken)));

        // Assert
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.All(
            responses.Where(response => response.StatusCode != HttpStatusCode.OK),
            response => Assert.Equal(HttpStatusCode.Conflict, response.StatusCode));

        int users = await factory.ExecuteScopeAsync(services =>
            services.GetRequiredService<ApplicationDbContext>().Users.CountAsync());

        Assert.Equal(1, users);
    }
}
