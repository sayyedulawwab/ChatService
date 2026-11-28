using System.Net;
using System.Net.Http.Json;
using ChatService.API.Controllers.Rooms;
using ChatService.Application.Rooms;
using ChatService.Domain.Rooms;
using ChatService.Infrastructure;
using ChatService.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChatService.IntegrationTests.Rooms;

public sealed class JoinRoomTests(IntegrationTestFactory factory)
{
    [Fact]
    public async Task JoinRoom_ShouldAddMember_WhenRoomIsPublic()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser owner = await factory.CreateUserAsync("Jane");
        TestUser joiner = await factory.CreateUserAsync("John");
        Guid roomId = await RoomData.CreateAsync(owner);

        // Act
        HttpResponseMessage response = await joiner.Client.PostAsync($"/api/v1/rooms/{roomId}/join", content: null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        RoomSummaryResponse? room = await response.Content.ReadFromJsonAsync<RoomSummaryResponse>(TestContext.Current.CancellationToken);
        Assert.True(room!.IsMember);
        Assert.Equal(2, room.MemberCount);
    }

    [Fact]
    public async Task JoinRoom_ShouldReturnForbidden_WhenPrivateRoomPasswordIsWrong()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser owner = await factory.CreateUserAsync("Jane");
        TestUser joiner = await factory.CreateUserAsync("John");
        Guid roomId = await RoomData.CreateAsync(owner, password: "room-password");

        // Act
        HttpResponseMessage response = await joiner.Client.PostAsJsonAsync($"/api/v1/rooms/{roomId}/join", new JoinRoomRequest("wrong"), TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Forbidden, RoomErrors.InvalidPassword.Name);
        Assert.Equal(1, await MemberCountAsync());
    }

    [Fact]
    public async Task JoinRoom_ShouldAddMember_WhenPrivateRoomPasswordIsRight()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser owner = await factory.CreateUserAsync("Jane");
        TestUser joiner = await factory.CreateUserAsync("John");
        Guid roomId = await RoomData.CreateAsync(owner, password: "room-password");

        // Act
        HttpResponseMessage response = await joiner.Client.PostAsJsonAsync($"/api/v1/rooms/{roomId}/join", new JoinRoomRequest("room-password"), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, await MemberCountAsync());
    }

    [Fact]
    public async Task JoinRoom_ShouldReturnConflict_WhenUserIsAlreadyAMember()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser owner = await factory.CreateUserAsync("Jane");
        Guid roomId = await RoomData.CreateAsync(owner);

        // Act
        HttpResponseMessage response = await owner.Client.PostAsync($"/api/v1/rooms/{roomId}/join", content: null, TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, RoomErrors.MemberAlreadyExists.Name);
    }

    [Fact]
    public async Task JoinRoom_ShouldReturnNotFound_WhenRoomDoesNotExist()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser joiner = await factory.CreateUserAsync("John");

        // Act
        HttpResponseMessage response = await joiner.Client.PostAsync($"/api/v1/rooms/{Guid.NewGuid()}/join", content: null, TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.NotFound, RoomErrors.NotFound.Name);
    }

    [Fact]
    public async Task JoinRoom_ShouldStoreOneMembership_WhenTheSameUserJoinsConcurrently()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser owner = await factory.CreateUserAsync("Jane");
        TestUser joiner = await factory.CreateUserAsync("John");
        Guid roomId = await RoomData.CreateAsync(owner);

        // Act
        HttpResponseMessage[] responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            joiner.Client.PostAsync($"/api/v1/rooms/{roomId}/join", content: null, TestContext.Current.CancellationToken)));

        // Assert
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.All(
            responses.Where(response => response.StatusCode != HttpStatusCode.OK),
            response => Assert.Equal(HttpStatusCode.Conflict, response.StatusCode));
        Assert.Equal(2, await MemberCountAsync());
    }

    [Fact]
    public async Task JoinRoomByInvite_ShouldSkipThePassword_AndSucceedTwice()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser owner = await factory.CreateUserAsync("Jane");
        TestUser joiner = await factory.CreateUserAsync("John");
        Guid roomId = await RoomData.CreateAsync(owner, password: "room-password");
        string inviteCode = (await RoomData.GetAsync(owner, roomId)).InviteCode!;

        // Act
        HttpResponseMessage first = await joiner.Client.PostAsync($"/api/v1/rooms/invites/{inviteCode}/join", content: null, TestContext.Current.CancellationToken);
        HttpResponseMessage second = await joiner.Client.PostAsync($"/api/v1/rooms/invites/{inviteCode}/join", content: null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(2, await MemberCountAsync());
    }

    [Fact]
    public async Task JoinRoomByInvite_ShouldReturnNotFound_WhenCodeIsUnknown()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser joiner = await factory.CreateUserAsync("John");

        // Act
        HttpResponseMessage response = await joiner.Client.PostAsync("/api/v1/rooms/invites/unknown/join", content: null, TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.NotFound, RoomErrors.InviteNotFound.Name);
    }

    [Fact]
    public async Task GetRoom_ShouldReturnForbidden_WhenRoomIsPrivateAndUserIsNotAMember()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser owner = await factory.CreateUserAsync("Jane");
        TestUser other = await factory.CreateUserAsync("John");
        Guid roomId = await RoomData.CreateAsync(owner, password: "room-password");

        // Act
        HttpResponseMessage response = await other.Client.GetAsync($"/api/v1/rooms/{roomId}", TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Forbidden, RoomErrors.NotMember.Name);
    }

    [Fact]
    public async Task GetRoom_ShouldHideInviteCodeAndMembers_WhenUserIsNotAMemberOfAPublicRoom()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser owner = await factory.CreateUserAsync("Jane");
        TestUser other = await factory.CreateUserAsync("John");
        Guid roomId = await RoomData.CreateAsync(owner);

        // Act
        RoomDetailsResponse room = await RoomData.GetAsync(other, roomId);

        // Assert
        Assert.False(room.IsMember);
        Assert.Null(room.InviteCode);
        Assert.Empty(room.Members);
    }

    [Fact]
    public async Task LeaveRoom_ShouldDeleteMembership_AndReturnForbiddenTheSecondTime()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser owner = await factory.CreateUserAsync("Jane");
        TestUser member = await factory.CreateUserAsync("John");
        Guid roomId = await RoomData.CreateAsync(owner);
        await member.Client.PostAsync($"/api/v1/rooms/{roomId}/join", content: null, TestContext.Current.CancellationToken);

        // Act
        HttpResponseMessage first = await member.Client.DeleteAsync($"/api/v1/rooms/{roomId}/membership", TestContext.Current.CancellationToken);
        HttpResponseMessage second = await member.Client.DeleteAsync($"/api/v1/rooms/{roomId}/membership", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        await ProblemAssert.HasCodeAsync(second, HttpStatusCode.Forbidden, RoomErrors.NotMember.Name);
        Assert.Equal(1, await MemberCountAsync());
    }

    private Task<int> MemberCountAsync() =>
        factory.ExecuteScopeAsync(services => services.GetRequiredService<ApplicationDbContext>().Rooms
            .SelectMany(room => room.Members)
            .CountAsync());
}
