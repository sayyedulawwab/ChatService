using System.Net;
using ChatService.Domain.Rooms;
using ChatService.IntegrationTests.Infrastructure;

namespace ChatService.IntegrationTests.Rooms;

public sealed class RoomMessagesTests(IntegrationTestFactory factory)
{
    [Fact]
    public async Task GetRoomMessages_ShouldReturnForbidden_WhenUserIsNotAMember()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser owner = await factory.CreateUserAsync("Jane");
        TestUser outsider = await factory.CreateUserAsync("John");
        Guid roomId = await RoomData.CreateAsync(owner);

        // Act
        HttpResponseMessage response = await outsider.Client.GetAsync($"/api/v1/rooms/{roomId}/messages", TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Forbidden, RoomErrors.NotMember.Name);
    }

    [Fact]
    public async Task GetRoomMessages_ShouldReturnNotFound_WhenRoomDoesNotExist()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser user = await factory.CreateUserAsync("Jane");

        // Act
        HttpResponseMessage response = await user.Client.GetAsync($"/api/v1/rooms/{Guid.CreateVersion7()}/messages", TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.NotFound, RoomErrors.NotFound.Name);
    }
}
