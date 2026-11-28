using ChatService.Domain.Abstractions;
using ChatService.Domain.Users;

namespace ChatService.Domain.Rooms;

/// <summary>A user's membership of a room. Created and removed only through <see cref="Room"/>.</summary>
public sealed class Member : Entity<MemberId>
{
    private Member(MemberId id, UserId userId, RoomId roomId, Role role, DateTime joinedOnUtc) : base(id)
    {
        UserId = userId;
        RoomId = roomId;
        Role = role;
        JoinedOnUtc = joinedOnUtc;
    }

    public UserId UserId { get; private set; }
    public RoomId RoomId { get; private set; }
    public Role Role { get; private set; }
    public DateTime JoinedOnUtc { get; private set; }

    internal static Member Create(UserId userId, RoomId roomId, Role role, DateTime joinedOnUtc)
    {
        return new Member(MemberId.New(), userId, roomId, role, joinedOnUtc);
    }
}
