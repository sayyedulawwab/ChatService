using System.Net;
using System.Net.Http.Json;
using ChatService.API.Controllers.Rooms;
using ChatService.Application.Rooms;
using ChatService.Domain.Conversations;
using ChatService.Infrastructure;
using ChatService.Infrastructure.Data;
using ChatService.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;

namespace ChatService.IntegrationTests.Rooms;

public sealed class CreateRoomTests(IntegrationTestFactory factory)
{
    [Fact]
    public async Task CreateRoom_ShouldStoreRoomWithCreatorAsAdminAndItsConversation_WhenRequestIsValid()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser owner = await factory.CreateUserAsync("Jane");

        // Act
        HttpResponseMessage response = await owner.Client.PostAsJsonAsync("/api/v1/rooms", new CreateRoomRequest("General", null), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Guid roomId = (await response.Content.ReadFromJsonAsync<API.Controllers.IdResponse>(TestContext.Current.CancellationToken))!.Id;

        RoomDetailsResponse room = await RoomData.GetAsync(owner, roomId);
        MemberResponse member = Assert.Single(room.Members);
        Assert.Equal(owner.Id, member.UserId);
        Assert.Equal("Admin", member.Role);
        Assert.False(room.IsPrivate);
        Assert.False(string.IsNullOrEmpty(room.InviteCode));

        long conversations = await factory.Services.GetRequiredService<MongoDbContext>().Conversations
            .CountDocumentsAsync(Builders<Conversation>.Filter.Eq(conversation => conversation.RoomId, new Domain.Rooms.RoomId(roomId)), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(1, conversations);
    }

    [Fact]
    public async Task CreateRoom_ShouldReturnBadRequest_WhenNameIsBlank()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser owner = await factory.CreateUserAsync("Jane");

        // Act
        HttpResponseMessage response = await owner.Client.PostAsJsonAsync("/api/v1/rooms", new CreateRoomRequest("   ", null), TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Validation.General");

        bool anyRoom = await factory.ExecuteScopeAsync(services => services.GetRequiredService<ApplicationDbContext>().Rooms.AnyAsync());
        Assert.False(anyRoom);
    }

    [Fact]
    public async Task GetRooms_ShouldHidePrivateRoomsTheUserIsNotIn()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser owner = await factory.CreateUserAsync("Jane");
        TestUser other = await factory.CreateUserAsync("John");
        await RoomData.CreateAsync(owner, "Public");
        await RoomData.CreateAsync(owner, "Secret", password: "room-password");

        // Act
        List<RoomSummaryResponse>? ownerRooms = await owner.Client.GetFromJsonAsync<List<RoomSummaryResponse>>("/api/v1/rooms", TestContext.Current.CancellationToken);
        List<RoomSummaryResponse>? otherRooms = await other.Client.GetFromJsonAsync<List<RoomSummaryResponse>>("/api/v1/rooms", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["Public", "Secret"], ownerRooms!.Select(room => room.Name));
        Assert.Equal(["Public"], otherRooms!.Select(room => room.Name));
    }
}
