using ChatService.Domain.Rooms;
using ChatService.Domain.Users;

namespace ChatService.Application.Rooms;

internal static class RoomMappings
{
    /// <summary>Requires <see cref="Room.Members"/> to be loaded.</summary>
    public static RoomSummaryResponse ToSummary(this Room room, long userId) => new()
    {
        Id = room.Id,
        Name = room.Name,
        IsPrivate = room.IsPrivate,
        MemberCount = room.Members.Count,
        IsMember = room.IsMember(userId)
    };

    public static MemberResponse ToResponse(this Member member, User user) => new()
    {
        UserId = member.UserId,
        Name = user.Name,
        Role = member.Role.ToString(),
        JoinedOn = member.JoinedOn
    };
}
