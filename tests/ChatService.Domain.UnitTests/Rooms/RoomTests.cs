using ChatService.Domain.Rooms;

namespace ChatService.Domain.UnitTests.Rooms;

public class RoomTests
{
    private static readonly DateTime Now = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_Should_CreatePublicRoom_WhenNoPasswordHash()
    {
        var room = Room.Create("  General ", passwordHash: null, "abc123", Now);

        Assert.Equal("General", room.Name);
        Assert.False(room.IsPrivate);
        Assert.Equal("abc123", room.InviteCode);
        Assert.Empty(room.Members);
    }

    [Fact]
    public void Create_Should_CreatePrivateRoom_WhenPasswordHashGiven()
    {
        var room = Room.Create("Team", "100000:salt:hash", "abc123", Now);

        Assert.True(room.IsPrivate);
    }

    [Theory]
    [InlineData("", "abc123")]
    [InlineData("  ", "abc123")]
    [InlineData("General", "")]
    public void Create_Should_Throw_WhenNameOrInviteCodeMissing(string name, string inviteCode)
    {
        Assert.Throws<ArgumentException>(() => Room.Create(name, null, inviteCode, Now));
    }

    [Fact]
    public void AddMember_Should_AddMemberWithRole()
    {
        var room = Room.Create("General", null, "abc123", Now);

        var member = room.AddMember(userId: 5, Role.Admin, Now);

        Assert.True(room.IsMember(5));
        Assert.Equal(Role.Admin, member.Role);
        Assert.Equal(Now, member.JoinedOn);
    }

    [Fact]
    public void AddMember_Should_Throw_WhenAlreadyMember()
    {
        var room = Room.Create("General", null, "abc123", Now);
        room.AddMember(5, Role.Member, Now);

        Assert.Throws<InvalidOperationException>(() => room.AddMember(5, Role.Member, Now));
    }

    [Fact]
    public void RemoveMember_Should_RemoveOnlyThatMember()
    {
        var room = Room.Create("General", null, "abc123", Now);
        room.AddMember(5, Role.Admin, Now);
        room.AddMember(6, Role.Member, Now);

        room.RemoveMember(6);

        Assert.True(room.IsMember(5));
        Assert.False(room.IsMember(6));
    }

    [Fact]
    public void RemoveMember_Should_Throw_WhenNotMember()
    {
        var room = Room.Create("General", null, "abc123", Now);

        Assert.Throws<InvalidOperationException>(() => room.RemoveMember(6));
    }
}
