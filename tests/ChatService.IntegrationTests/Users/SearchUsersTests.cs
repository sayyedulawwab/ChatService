using System.Net.Http.Json;
using ChatService.Application.Users;
using ChatService.IntegrationTests.Infrastructure;

namespace ChatService.IntegrationTests.Users;

public sealed class SearchUsersTests(IntegrationTestFactory factory)
{
    [Fact]
    public async Task SearchUsers_ShouldMatchNamePartInAnyCase_AndLeaveOutTheCaller()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser caller = await factory.CreateUserAsync("Annie");
        await factory.CreateUserAsync("Joanna");
        await factory.CreateUserAsync("Bob");

        // Act
        List<UserResponse>? users = await caller.Client.GetFromJsonAsync<List<UserResponse>>("/api/v1/users?search=ANN", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["Joanna"], users!.Select(user => user.Name));
    }

    [Fact]
    public async Task SearchUsers_ShouldTreatLikeWildcardsAsText()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser caller = await factory.CreateUserAsync("Jane");
        await factory.CreateUserAsync("Bob");

        // Act
        List<UserResponse>? users = await caller.Client.GetFromJsonAsync<List<UserResponse>>("/api/v1/users?search=%25", TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(users!);
    }

    [Fact]
    public async Task SearchUsers_ShouldNotMatchEmails()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser caller = await factory.CreateUserAsync("Jane");
        await factory.CreateUserAsync("Bob");

        // Act
        List<UserResponse>? users = await caller.Client.GetFromJsonAsync<List<UserResponse>>("/api/v1/users?search=example.com", TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(users!);
    }
}
