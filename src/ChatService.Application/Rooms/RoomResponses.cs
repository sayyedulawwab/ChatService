using ChatService.Domain.Rooms;
using ChatService.Domain.Users;

namespace ChatService.Application.Rooms;

// The room summary is built the same way by the list, invite and join use cases.
internal static class RoomResponses
{
    /// <summary>Requires <see cref="Room.Members"/> to be loaded.</summary>
    public static RoomSummaryResponse Summary(Room room, UserId userId) => new()
    {
        Id = room.Id.Value,
        Name = room.Name.Value,
        IsPrivate = room.IsPrivate,
        MemberCount = room.Members.Count,
        IsMember = room.IsMember(userId)
    };

    public static MemberResponse Member(Member member, string name) => new()
    {
        UserId = member.UserId.Value,
        Name = name,
        Role = member.Role.ToString(),
        JoinedOnUtc = member.JoinedOnUtc
    };
}
