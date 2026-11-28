using ChatService.Domain.Abstractions;
using ChatService.Domain.Users;

namespace ChatService.Domain.Rooms;

public sealed class Room : Entity<RoomId>
{
    public const int InviteCodeMaxLength = 32;

    private readonly List<Member> _members = [];

    private Room(RoomId id, RoomName name, string? passwordHash, string inviteCode, DateTime createdOnUtc) : base(id)
    {
        Name = name;
        PasswordHash = passwordHash;
        InviteCode = inviteCode;
        CreatedOnUtc = createdOnUtc;
    }

    public RoomName Name { get; private set; }

    /// <summary>Null for a public room.</summary>
    public string? PasswordHash { get; private set; }

    /// <summary>Joining with this code skips the password, so only members see it.</summary>
    public string InviteCode { get; private set; }

    public DateTime CreatedOnUtc { get; private set; }

    public IReadOnlyList<Member> Members => _members;

    public bool IsPrivate => PasswordHash is not null;

    /// <summary>Creates the room with its creator as its first member and admin.</summary>
    public static Room Create(RoomName name, string? passwordHash, string inviteCode, UserId creatorId, DateTime createdOnUtc)
    {
        var room = new Room(RoomId.New(), name, passwordHash, inviteCode, createdOnUtc);

        room._members.Add(Member.Create(creatorId, room.Id, Role.Admin, createdOnUtc));

        return room;
    }

    public bool IsMember(UserId userId) => _members.Exists(member => member.UserId == userId);

    public Result<Member> AddMember(UserId userId, DateTime joinedOnUtc)
    {
        if (IsMember(userId))
        {
            return Result.Failure<Member>(RoomErrors.MemberAlreadyExists);
        }

        var member = Member.Create(userId, Id, Role.Member, joinedOnUtc);

        _members.Add(member);

        return member;
    }

    public Result RemoveMember(UserId userId)
    {
        Member? member = _members.Find(member => member.UserId == userId);

        if (member is null)
        {
            return Result.Failure(RoomErrors.NotMember);
        }

        _members.Remove(member);

        return Result.Success();
    }
}
