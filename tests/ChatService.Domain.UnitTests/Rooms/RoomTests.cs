using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;

namespace ChatService.Domain.UnitTests.Rooms;

public class RoomTests
{
    private static readonly DateTime Now = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

    private static Room CreateRoom(UserId creatorId, string? passwordHash = null) =>
        Room.Create(RoomName.Create("General").Value, passwordHash, "invite", creatorId, Now);

    [Fact]
    public void Create_Should_AddCreatorAsAdmin()
    {
        var creatorId = UserId.New();

        Room room = CreateRoom(creatorId);

        Member member = Assert.Single(room.Members);
        Assert.Equal(creatorId, member.UserId);
        Assert.Equal(Role.Admin, member.Role);
        Assert.Equal(room.Id, member.RoomId);
    }

    [Fact]
    public void Create_Should_BePrivate_WhenPasswordHashIsSet()
    {
        Room room = CreateRoom(UserId.New(), passwordHash: "hash");

        Assert.True(room.IsPrivate);
    }

    [Fact]
    public void Create_Should_BePublic_WhenPasswordHashIsNull()
    {
        Room room = CreateRoom(UserId.New());

        Assert.False(room.IsPrivate);
    }

    [Fact]
    public void AddMember_Should_AddMemberRole_WhenUserIsNotAMember()
    {
        Room room = CreateRoom(UserId.New());
        var userId = UserId.New();

        Result<Member> result = room.AddMember(userId, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(Role.Member, result.Value.Role);
        Assert.True(room.IsMember(userId));
        Assert.Equal(2, room.Members.Count);
    }

    [Fact]
    public void AddMember_Should_ReturnMemberAlreadyExists_WhenUserIsAMember()
    {
        var creatorId = UserId.New();
        Room room = CreateRoom(creatorId);

        Result<Member> result = room.AddMember(creatorId, Now);

        Assert.Equal(RoomErrors.MemberAlreadyExists, result.Error);
        Assert.Single(room.Members);
    }

    [Fact]
    public void RemoveMember_Should_RemoveMember_WhenUserIsAMember()
    {
        Room room = CreateRoom(UserId.New());
        var userId = UserId.New();
        room.AddMember(userId, Now);

        Result result = room.RemoveMember(userId);

        Assert.True(result.IsSuccess);
        Assert.False(room.IsMember(userId));
    }

    [Fact]
    public void RemoveMember_Should_ReturnNotMember_WhenUserIsNotAMember()
    {
        Room room = CreateRoom(UserId.New());

        Result result = room.RemoveMember(UserId.New());

        Assert.Equal(RoomErrors.NotMember, result.Error);
        Assert.Single(room.Members);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RoomNameCreate_Should_ReturnInvalid_WhenNameIsBlank(string? name)
    {
        Result<RoomName> result = RoomName.Create(name);

        Assert.Equal(RoomName.Invalid, result.Error);
    }

    [Fact]
    public void RoomNameCreate_Should_ReturnInvalid_WhenNameIsTooLong()
    {
        Result<RoomName> result = RoomName.Create(new string('a', RoomName.MaxLength + 1));

        Assert.Equal(RoomName.Invalid, result.Error);
    }

    [Fact]
    public void RoomNameCreate_Should_Trim_WhenNameHasSurroundingSpaces()
    {
        Result<RoomName> result = RoomName.Create("  General  ");

        Assert.Equal("General", result.Value.Value);
    }
}
